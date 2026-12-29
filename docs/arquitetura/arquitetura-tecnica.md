# Arquitetura Técnica — Publica+

> **Referência de domínio:** [context-map.md](context-map.md) | [linguagem-ubiqua.md](linguagem-ubiqua.md)  
> **Regras backend obrigatórias:** `.agent/rules/padroes-backend.md`  
> **Público-alvo:** Estudantes da UFABC (otimizado para tablet Samsung Galaxy Tab S6, abordagem **Online-first no MVP**).  
> **Cloud alvo:** Microsoft Azure.

---

## 1. Visão Geral da Arquitetura no Microsoft Azure

O **Publica+** adota uma arquitetura de **microsserviços em monorepo**, orientada a eventos, com todos os Bounded Contexts, microsserviços e código em **português (pt-BR)** e nomes **orientados à solução/capacidade**. Os serviços são implementados em **.NET (C#)** seguindo **REST à risca**, **OpenAPI + Scalar**, **Wolverine** com **PostgreSQL** como banco relacional (isolado por serviço) e como **transactional outbox / fila de mensageria**.

Topologia no **Microsoft Azure**:
- **Azure Static Web Apps:** hospeda a SPA **React + Vite + TypeScript** com **Excalidraw** (canvas manuscrito) e **Web Speech API** (transcrição de áudio no navegador para Feynman).
- **Azure Container Apps:** hospeda o **API Gateway (.NET + YARP)**, o **Identity Broker (OIDC)**, os **6 microsserviços de domínio** e os **3 microsserviços dedicados de plataforma**.
- **Azure Database for PostgreSQL – Flexible Server:** isolamento lógico por serviço (bancos/schemas dedicados + tabelas de outbox e filas do Wolverine), acessado diretamente da camada `Domain` via **EF Core / Npgsql**.
- **Storage compatível com S3:** encapsulado exclusivamente pelo `GestaoDocumentos.Service` (classe `BlobStorage` na camada `Semantic`).
- **Google Gemini (Texto e Multimodal):** encapsulado exclusivamente pelo `OrquestracaoIA.Service` via **`Microsoft.Extensions.AI`** na camada `Semantic`.

---

## 2. Mapeamento: Microsserviços .NET (Domínio e Plataforma)

| Categoria | Microsserviço / Componente | Bounded Context / Capacidade | Persistência | Responsabilidades Principais |
|---|---|---|---|---|
| **Identidade (Generic)** | `Identity Broker` (OIDC) | Identidade e Acesso (IAM) | PostgreSQL (`iam_db`) | Federação OIDC (**Google**, **Apple**, **Microsoft Entra ID**); emite o **JWT final já com todas as claims importantes** para trafegar entre microsserviços (**sem** Token Exchange). |
| **Domínio (Supporting)** | `CatalogoCurricular.Service` | Catálogo Curricular (seed) | PostgreSQL (`catalogo_curricular_db`) | Seed global somente leitura de PPCs, `T-P-E-I`, ofertas por quadrimestre e Shared Kernel (`TPEI`, `CategoriaCurricular`). |
| **Domínio (Core)** | `PlanejamentoIntegralizacao.Service` | Planejamento de Integralização | PostgreSQL (`planejamento_integralizacao_db`) | Onboarding SIGAA (ou manual), Matriz Curricular (`108 / 202 / 310 cr`), Realocação em Cadeia (profundidade máx. 25), Histórico LIFO (até 20 ações) e cálculo de `CR/CA/CP`. |
| **Domínio (Core)** | `CuradoriaPlanosListas.Service` | Curadoria de Planos e Listas | PostgreSQL (`curadoria_planos_listas_db`) | Fluxo `Nova Matéria`, versionamento de planos de ensino, curadoria de conceitos, listas de exercícios agrupadas por conceito e gabaritos. |
| **Domínio (Core)** | `EstudoCadernoDiagnostico.Service` | Estudo, Caderno e Diagnóstico | PostgreSQL (`estudo_caderno_db`) | Workspace Excalidraw (folha pautada, 3 ferramentas, botão S Pen = borracha) e fluxo `Lista Guiada & OCR` com diagnóstico passo a passo. |
| **Domínio (Core)** | `ValidacaoAtivaFeynman.Service` | Validação Ativa (Método Feynman) | PostgreSQL (`validacao_feynman_db`) | Entrada `Texto \| Áudio` (Web Speech API) + `Canvas de Apoio`; modos `SemConsulta` (teto `Dominado`) vs `ComConsulta` (teto `EmRevisao`); evolução de domínio. |
| **Domínio (Supporting)** | `ConsolidacaoRevisaoLembretes.Service` | Consolidação, Revisão e Lembretes | PostgreSQL (`consolidacao_revisao_db`) | Projeções Wolverine: 1 Mapa Mental por disciplina (colorido pelo status Feynman), visão `Revisão de Prova` (fora do conceito) e `Mural de Lembretes`. |
| **Plataforma (Supporting)** | `GestaoDocumentos.Service` | Gestão de Documentos | PostgreSQL (`documentos_db`) + S3 (`BlobStorage`) | Upload/download seguro (URLs assinadas) e descarte temporário (LGPD) de PDFs SIGAA, planos de ensino, listas e snapshots de canvas. |
| **Plataforma (Supporting)** | `OrquestracaoIA.Service` | Orquestração de IA | PostgreSQL (`orquestracao_ia_db`) | Camada agnóstica `Microsoft.Extensions.AI` → **Google Gemini Multimodal** para parser SIGAA (filtro LGPD), divisão de conceitos, OCR diagnóstico e avaliação Feynman. |
| **Plataforma (Supporting)** | `IndexacaoVideoaulas.Service` | Indexação de Videoaulas | PostgreSQL (`videoaulas_db`) | Indexação de videoaulas públicas do YouTube por conceito e `MarcadorDeMinuto` para o painel lateral retrátil. |

---

## 3. Arquitetura Interna dos Microsserviços (.NET)

Todos os microsserviços seguem rigidamente as regras de `.agent/rules/padroes-backend.md`:

### 3.1 Camadas Obrigatórias
1. **`Domain`**:
   - Entidades e agregados sempre `class`, com **Strongly Typed IDs** (`readonly record struct`, nunca `Guid`/`int`/`string` crus).
   - Value Objects sempre `record struct` ou `struct`.
   - **Repositórios implementados diretamente no `Domain`** acessando PostgreSQL via **EF Core / Npgsql** (sem camada intermediária de infraestrutura/abstração).
   - Serviços de domínio, factories, errors e builders.
2. **`Application`**:
   - Endpoints **REST à risca**, documentados com **OpenAPI + Scalar**.
   - **Sem DTOs:** objetos de domínio entram e saem diretamente via **Input/Output Formatters** customizados baseados em **Data Annotations** (padrão Mark Seemann):
     - `POST /recurso`: não recebe `id` no payload.
     - `PUT /recurso/{id}`: recebe o `id` exclusivamente via **route param**, nunca no body; o formatter entrega a entidade já construída/validada.
     - Identidade e claims do estudante já chegam formatadas a partir do JWT.
   - Consumidores de fila/outbox (**Wolverine**), workers e serviços de aplicação (**apenas** quando houver reuso real entre APIs e lógica orquestrando o `Domain`).
3. **`Semantic`**:
   - Abstrações concretas de capacidade externa com **inputs e outputs 100% agnósticos de provedor** (ex.: `BlobStorage` encapsulando o SDK S3 no `GestaoDocumentos.Service`, `ProvedorMultimodalIA` encapsulando `Microsoft.Extensions.AI` → Gemini no `OrquestracaoIA.Service`). Quando há SDK oficial, a `Semantic` chama-o diretamente sem precisar de `Syntactic`, sem vazar tipos do provedor.
4. **`Syntactic`**:
   - Usada **apenas** quando não há SDK/biblioteca oficial (ex.: chamadas HTTP cruas a APIs externas).

### 3.2 Restrições Rígidas de Design OO
- **Sem `interface`:** não criar interfaces por padrão (pedir permissão explícita ao usuário antes).
- **Sem métodos `private`:** não criar métodos privados por padrão — segregar responsabilidades em classes dedicadas (pedir permissão explícita ao usuário antes).

---

## 4. Identidade e Autenticação (JWT com Claims — Sem Token Exchange)

1. **Login Federado (OIDC):** A SPA redireciona o estudante ao **Identity Broker** via Authorization Code Flow com **PKCE**, federado com **Google**, **Apple** ou **Microsoft Entra ID** (trazendo nome, e-mail e foto, sem senhas locais).
2. **Token Final com Claims:** O **Identity Broker** emite o Access Token JWT já contendo **todas as claims importantes** do estudante (identificador, perfil conectado, escopos/vínculo) para trafegar diretamente entre o API Gateway e todos os microsserviços.
3. **Sem Token Exchange:** Os microsserviços validam o JWT recebido e extraem as claims diretamente via formatters/middleware, sem realizar chamadas extras de Token Exchange (RFC 8693) por microsserviço.

---

## 5. Mensageria Confiável: Wolverine + PostgreSQL (Outbox e Filas)

- **Transactional Outbox:** Toda alteração de agregado no `Domain` (EF Core / Npgsql) e a publicação do evento de integração ocorrem na **mesma transação PostgreSQL** via Wolverine.
- **Filas Duráveis em PostgreSQL:** Tabelas dedicadas do Wolverine no PostgreSQL operam como transporte de filas entre os microsserviços, com retentativas automáticas, *dead-letter queues* e idempotência por `EnvelopeId`.

---

## 6. Estratégia de Monorepo

```text
publicaplus/
├── apps/
│   └── web/                                        # SPA React + Vite + TypeScript + Excalidraw + Web Speech API
├── services/
│   ├── gateway/                                    # API Gateway (.NET + YARP)
│   ├── catalogo-curricular/                        # CatalogoCurricular.Service (Domain / Application)
│   ├── planejamento-integralizacao/                # PlanejamentoIntegralizacao.Service (Domain / Application)
│   ├── curadoria-planos-listas/                    # CuradoriaPlanosListas.Service (Domain / Application)
│   ├── estudo-caderno-diagnostico/                 # EstudoCadernoDiagnostico.Service (Domain / Application)
│   ├── validacao-ativa-feynman/                    # ValidacaoAtivaFeynman.Service (Domain / Application)
│   ├── consolidacao-revisao-lembretes/             # ConsolidacaoRevisaoLembretes.Service (Domain / Application)
│   ├── gestao-documentos/                          # GestaoDocumentos.Service (Domain / Application / Semantic: BlobStorage)
│   ├── orquestracao-ia/                            # OrquestracaoIA.Service (Domain / Application / Semantic: Microsoft.Extensions.AI)
│   └── indexacao-videoaulas/                       # IndexacaoVideoaulas.Service (Domain / Application / Semantic / Syntactic)
├── libs/
│   ├── PublicaPlus.NucleoCompartilhado/            # Shared Kernel (TPEI, CategoriaCurricular, Quadrimestre, Strongly Typed IDs)
│   ├── PublicaPlus.Contratos/                      # Eventos de integração versionados (Wolverine)
│   └── PublicaPlus.FormatadoresHttp/               # Input/Output Formatters (Data Annotations, sem DTOs) + Scalar/OpenAPI
├── infra/                                          # IaC Azure, Docker Compose local, seeds UFABC
└── docs/
    └── arquitetura/                                # Context Map, Linguagem Ubíqua, Arquitetura Técnica e Diagramas C4
```

---

## 7. Diagramas C4 (Mermaid)

| Nível C4 | Escopo | Arquivo |
|---|---|---|
| **Nível 1 — System Context** | Estudante UFABC, Publica+ e sistemas externos (OIDC, Gemini, YouTube, PDF SIGAA) | [c4-contexto.mermaid](diagramas/c4-contexto.mermaid) |
| **Nível 2 — Containers** | SPA, API Gateway, Identity Broker (JWT com claims), 6 microsserviços de domínio, 3 microsserviços de plataforma, PostgreSQL e S3 | [c4-containers.mermaid](diagramas/c4-containers.mermaid) |
| **Nível 3 — Componentes (Planejamento e Catálogo)** | `PlanejamentoIntegralizacao.Service`, `CatalogoCurricular.Service`, `GestaoDocumentos.Service` e `OrquestracaoIA.Service` com camadas `Domain`/`Application`/`Semantic` | [c4-componentes-formacao.mermaid](diagramas/c4-componentes-formacao.mermaid) |
| **Nível 3 — Componentes (Estudo, Feynman e Consolidação)** | `EstudoCadernoDiagnostico.Service`, `ValidacaoAtivaFeynman.Service`, `ConsolidacaoRevisaoLembretes.Service`, `GestaoDocumentos.Service` e `OrquestracaoIA.Service` | [c4-componentes-estudo.mermaid](diagramas/c4-componentes-estudo.mermaid) |
