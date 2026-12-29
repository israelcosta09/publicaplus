# Context Map — Publica+ (Arquitetura DDD)

> **Alinhamento:** UI definitiva (22 telas no Penpot), regras normativas do Especialista de Domínio (`.agent/workflows/especialista-de-dominio.md`, seções `§0`–`§11`) e padrões backend `.NET` (`.agent/rules/padroes-backend.md`).
> **Glossário oficial:** ver [linguagem-ubiqua.md](linguagem-ubiqua.md).

## 1. Classificação de Subdomínios e Microsserviços (pt-BR orientados à solução)

Todos os Bounded Contexts e microsserviços seguem nomes em **português (pt-BR)** orientados à **solução/capacidade**, incluindo subdomínios de plataforma dedicados:

| Tipo | Subdomínio | Bounded Context | Microsserviço Dedicado | Justificativa |
|---|---|---|---|---|
| **Core** | Planejamento de Integralização (matriz, progresso e realocação em cadeia) | Planejamento de Integralização | `PlanejamentoIntegralizacao.Service` | Regras complexas de realocação em cadeia, prioridades, LIFO e metas `108 / 202 / 310 cr` (§5, §7, §10) |
| **Core** | Curadoria de Planos, Listas e Conceitos | Curadoria de Planos e Listas | `CuradoriaPlanosListas.Service` | Fluxo `Nova Matéria`, curadoria de conceitos e listas agrupadas por conceito (§8, §9) |
| **Core** | Estudo em Caderno Digital e Diagnóstico OCR | Estudo, Caderno e Diagnóstico | `EstudoCadernoDiagnostico.Service` | Folha pautada para tablet (Excalidraw, toolbar 3 botões) + OCR passo a passo (§8) |
| **Core** | Validação Ativa de Domínio (Método Feynman) | Validação Ativa (Método Feynman) | `ValidacaoAtivaFeynman.Service` | Motor pedagógico com `Texto/Áudio + Canvas`, modos `Sem/Com consulta` e evolução de domínio (§8) |
| **Supporting** | Catálogo Curricular UFABC (seed) | Catálogo Curricular | `CatalogoCurricular.Service` | Base global somente leitura de PPCs, `T-P-E-I` e ofertas por quadrimestre (§5, §6, §7, §9, §10) |
| **Supporting** | Onboarding e Ingestão SIGAA | Planejamento de Integralização | `PlanejamentoIntegralizacao.Service` | Fluxo de entrada (BI + curso + quadrimestre) via PDF SIGAA (LGPD) ou seleção manual (§9) |
| **Supporting** | Cálculo de Desempenho Acadêmico (CR/CA/CP) | Planejamento de Integralização | `PlanejamentoIntegralizacao.Service` | Cálculo normativo puro de coeficientes e transbordamento de créditos (§1, §5, §9) |
| **Supporting** | Consolidação, Revisão de Prova e Lembretes | Consolidação, Revisão e Lembretes | `ConsolidacaoRevisaoLembretes.Service` | 1 mapa mental por disciplina (status Feynman), visão `Revisão de Prova` e `Mural de Lembretes` (§8) |
| **Supporting (Plataforma)** | Indexação de Videoaulas por Minuto | Indexação de Videoaulas | `IndexacaoVideoaulas.Service` | Indexação aberta do YouTube vinculada a conceitos e timestamps no painel lateral (§8, §9) |
| **Supporting (Plataforma)** | Gestão de Documentos e Mídias | Gestão de Documentos | `GestaoDocumentos.Service` | Upload/download seguro e descarte temporário (S3 via `BlobStorage`) de PDFs SIGAA, planos, listas e snapshots |
| **Supporting (Plataforma)** | Orquestração de IA e OCR Multimodal | Orquestração de IA | `OrquestracaoIA.Service` | Camada agnóstica (`Microsoft.Extensions.AI` → Google Gemini Multimodal) para parser SIGAA, conceitos, OCR e Feynman |
| **Generic** | Autenticação Federada OIDC | Identidade e Acesso (IAM) | `Identity Broker` (OIDC) | Provedores prontos (Google, Apple, Entra ID); emite token final já com todas as claims importantes (sem Token Exchange) (§9) |

---

## 2. Bounded Contexts de Domínio

### 1. Identidade e Acesso (IAM) — *Generic* (`Identity Broker`)
- **Propósito:** autenticar o estudante exclusivamente via OIDC (Google, Apple, Microsoft Entra ID), obtendo nome e foto sem gestão própria de senha (§9). Emite o token JWT final já contendo todas as **claims importantes** para trafegar entre os microsserviços (**sem** Token Exchange por microsserviço).
- **Agregados principais:** `ContaAutenticada`.
- **Eventos:** `UsuarioAutenticado`, `SessaoEncerrada`.
- **Relações:** OHS / Published Language para todos os microsserviços de domínio e plataforma; ACL com provedores OIDC externos.

### 2. Catálogo Curricular — *Supporting* (`CatalogoCurricular.Service`)
- **Propósito:** manter o seed global somente leitura de cursos/PPCs, disciplinas, créditos `T-P-E-I` (legado `T-P-I` com `E=0`), categorias, classificação por curso (`OBR|OL|OF`), ofertas por quadrimestre (1º/2º/3º) e prioridades de realocação (§5, §6, §7, §9, §10).
- **Agregados principais:** `CursoPPC`, `DisciplinaCatalogo`, `GradeDeOferta`.
- **Eventos:** `CatalogoPublicado`, `OfertaAtualizada`.
- **Relações:** OHS / Published Language para `PlanejamentoIntegralizacao.Service` e `CuradoriaPlanosListas.Service`; **Shared Kernel** (`TPEI`, `CategoriaCurricular`) com Planejamento de Integralização.

### 3. Planejamento de Integralização — *Core* (`PlanejamentoIntegralizacao.Service`)
- **Propósito:** unificar três capacidades fortemente coesas da jornada curricular do estudante:
  1. **Onboarding e Ingestão SIGAA:** seleção de BI (`BC&T`/`BC&H`) + curso específico + quadrimestre; upload do PDF do Histórico SIGAA (armazenamento temporário via `GestaoDocumentos.Service` + extração via `OrquestracaoIA.Service` com filtro LGPD descartando RG/CPF/nascimento/matrícula) ou seleção manual (Estado Vazio) (§9).
  2. **Formação e Realocação:** Matriz Curricular unificada + progresso (`108 / 202 / 310 cr`), `Lançar Nota e Realocação` (preview de realocação em cadeia, profundidade máx. 25, criação automática de quadrimestre) e `Histórico de Ajustes` (desfazer LIFO até 20 transações) (§2–§5, §7, §10).
  3. **Desempenho Acadêmico:** cálculo puro de `CR`, `CA`, `CP` por `T+P+E`, transbordamento de Opção Limitada para Livres e exposição de coeficientes importados do SIGAA (§1, §5, §9).
- **Agregados principais:** `PlanoDeFormacao`, `HistoricoDeAjustes`, `ImportacaoHistoricoSIGAA`, `BoletimDeCoeficientes`.
- **Eventos:** `HistoricoSIGAAImportado`, `OnboardingManualConcluido`, `GradeInicialMontada`, `StatusDisciplinaAlterado`, `DisciplinaRealocada`, `RealocacaoRevertida`, `QuadrimestreCriado`, `CoeficientesRecalculados`.
- **Relações:** Shared Kernel com `CatalogoCurricular.Service`; Customer/Supplier downstream de `GestaoDocumentos.Service` e `OrquestracaoIA.Service`; upstream para `CuradoriaPlanosListas.Service`.

### 4. Curadoria de Planos e Listas — *Core* (`CuradoriaPlanosListas.Service`)
- **Propósito:** suportar o fluxo `Nova Matéria` (vínculo ao seed UFABC, busca automática via `OrquestracaoIA.Service` ou upload do PDF via `GestaoDocumentos.Service`), versionamento por período letivo, **curadoria de conceitos** (adicionar, editar ou excluir conceitos antes de criar o caderno), ingestão de listas de exercícios agrupadas por conceito, gabaritos e preparação do estado `Antes de Corrigir` (§8, §9).
- **Agregados principais:** `DisciplinaDoAluno`, `PlanoDeEnsino`, `TaxonomiaDeConceitos`, `ListaDeExercicios`.
- **Eventos:** `PlanoDeEnsinoRegistrado`, `PlanoDeEnsinoVersionado`, `ConceitosIniciaisCurados`, `ListaRegistrada`, `TaxonomiaConfirmada`, `ExercicioEnviadoParaCorrecao`.
- **Relações:** **Partnership** com `EstudoCadernoDiagnostico.Service`; Customer/Supplier para `IndexacaoVideoaulas.Service`, `ValidacaoAtivaFeynman.Service` e `ConsolidacaoRevisaoLembretes.Service`.

### 5. Estudo, Caderno e Diagnóstico — *Core* (`EstudoCadernoDiagnostico.Service`)
- **Propósito:** prover o workspace `Anotações & Vídeo` (folha pautada Excalidraw otimizada para Galaxy Tab S6, toolbar de 3 botões: `Caneta` com botão lateral S Pen = borracha, `Marca-texto` e `Editor LaTeX`) e o fluxo `Lista Guiada & OCR` (`Antes de Corrigir` → `Corrigir com OCR` → Diagnóstico passo a passo apontando a etapa exata do erro e oferecendo atalho para Feynman) (§8).
- **Agregados principais:** `Caderno`, `ResolucaoDeExercicio`.
- **Eventos:** `AnotacaoSalva`, `ResolucaoSubmetida`, `DiagnosticoOCRGerado`, `ErroConceitualDetectado`.
- **Relações:** **Partnership** com `CuradoriaPlanosListas.Service` e `ValidacaoAtivaFeynman.Service`; consome `GestaoDocumentos.Service` (snapshots), `OrquestracaoIA.Service` (OCR multimodal) e `IndexacaoVideoaulas.Service` (painel lateral retrátil); publica eventos para `ConsolidacaoRevisaoLembretes.Service`.

### 6. Validação Ativa (Método Feynman) — *Core* (`ValidacaoAtivaFeynman.Service`)
- **Propósito:** operar o motor pedagógico paralelo ao exercício, acessível a qualquer momento por conceito/nó ou após erro conceitual no OCR. Combina entrada `Texto | Áudio` (transcrito via Web Speech API no navegador) + `Canvas de Apoio` sempre visível, transição `Antes de Avaliar` → `Avaliado`, modos `Sem consulta` (teto `Dominado`) vs `Com consulta` (teto `Em revisão`), avaliação frente à ementa via `OrquestracaoIA.Service` e atualização do status de domínio (§8).
- **Agregados principais:** `TentativaFeynman`, `DominioDoConceito`.
- **Eventos:** `TentativaFeynmanSubmetida`, `AvaliacaoFeynmanConcluida`, `StatusDominioAtualizado`.
- **Relações:** **Partnership** com `EstudoCadernoDiagnostico.Service`; consome `GestaoDocumentos.Service` e `OrquestracaoIA.Service`; publica `StatusDominioAtualizado` para `ConsolidacaoRevisaoLembretes.Service`.

### 7. Consolidação, Revisão e Lembretes — *Supporting* (`ConsolidacaoRevisaoLembretes.Service`)
- **Propósito:** manter (a) 1 **Mapa Mental** dinâmico por disciplina inteira (nós coloridos pelo status Feynman: `Não iniciado` → `Em revisão` → `Dominado`), (b) a visão consolidada de **Revisão de Prova** (fora do conteúdo individual de cada conceito) e (c) o **Mural de Lembretes** (título, data, tipo `Prova | Revisão | Entrega | Lista`, disciplina e descrição), isolado das telas de estudo (§8).
- **Agregados principais:** `MapaMental`, `PainelRevisaoDeProva`, `Lembrete`.
- **Eventos:** `MapaMentalAtualizado`, `RevisaoDeProvaConsolidada`, `LembreteRegistrado`, `LembreteConcluido`, `LembreteRemovido`.
- **Relações:** consumidor downstream (Published Language) de `CuradoriaPlanosListas.Service`, `EstudoCadernoDiagnostico.Service`, `ValidacaoAtivaFeynman.Service` e `IndexacaoVideoaulas.Service`.

---

## 3. Bounded Contexts de Plataforma / Suporte (Microsserviços Dedicados)

### 8. Gestão de Documentos — *Supporting / Plataforma* (`GestaoDocumentos.Service`)
- **Propósito:** centralizar upload, download seguro (URLs assinadas), metadados e descarte temporário (política LGPD para PDFs SIGAA) de arquivos binários: PDFs do Histórico SIGAA, planos de ensino, listas de exercícios e snapshots de canvas Excalidraw/Feynman. Encapsula o storage compatível com S3 via classe `BlobStorage` na camada `Semantic`.
- **Agregados principais:** `DocumentoArmazenado`.
- **Eventos:** `DocumentoCarregado`, `DocumentoDescartado`.
- **Relações:** OHS / Published Language para `PlanejamentoIntegralizacao.Service`, `CuradoriaPlanosListas.Service`, `EstudoCadernoDiagnostico.Service` e `ValidacaoAtivaFeynman.Service`.

### 9. Orquestração de IA — *Supporting / Plataforma* (`OrquestracaoIA.Service`)
- **Propósito:** encapsular todas as capacidades de Inteligência Artificial e OCR Multimodal através de uma camada agnóstica (`Microsoft.Extensions.AI` → Google Gemini Multimodal na camada `Semantic`), isolando prompts, versionamento de modelos, controle de custos e filtro LGPD para: (a) Parser do Histórico SIGAA, (b) extração e divisão de conceitos a partir de planos de ensino, (c) OCR matemático e diagnóstico passo a passo, e (d) avaliação pedagógica do Método Feynman.
- **Agregados principais:** `SolicitacaoInferenciaIA`.
- **Eventos:** `ExtracaoSIGAAConcluida`, `ConceitosSugeridosPorIA`, `DiagnosticoMultimodalConcluido`, `AvaliacaoFeynmanProcessada`.
- **Relações:** ACL sobre Google Gemini; OHS / Published Language para `PlanejamentoIntegralizacao.Service`, `CuradoriaPlanosListas.Service`, `EstudoCadernoDiagnostico.Service` e `ValidacaoAtivaFeynman.Service`.

### 10. Indexação de Videoaulas — *Supporting / Plataforma* (`IndexacaoVideoaulas.Service`)
- **Propósito:** indexar videoaulas públicas do YouTube por conceito e marcador de minuto exato do assunto (`MarcadorDeMinuto`), alimentando o painel lateral retrátil em `Anotações & Vídeo` e as referências do Mapa Mental (§8, §9).
- **Agregados principais:** `IndiceDeVideoaula`.
- **Eventos:** `VideoIndexado`, `MarcadorDeMinutoVinculado`.
- **Relações:** ACL / Conformist sobre YouTube; Customer/Supplier para `EstudoCadernoDiagnostico.Service` e `ConsolidacaoRevisaoLembretes.Service`.

---

## 4. Diagrama de Context Map

Diagrama fonte: [diagramas/context-map.mermaid](diagramas/context-map.mermaid)

### Justificativa das relações
- **Identidade (OHS / Published Language sem Token Exchange):** o `Identity Broker` emite o JWT já com todas as claims necessárias, simplificando a comunicação interna sem chamadas extras de troca de token por microsserviço.
- **Catálogo Curricular → Planejamento / Curadoria (OHS / Shared Kernel):** seed global somente leitura com `TPEI` e `CategoriaCurricular` compartilhados (§5, §9, §10).
- **Serviços de Plataforma (`GestaoDocumentos.Service`, `OrquestracaoIA.Service`, `IndexacaoVideoaulas.Service`):** isolam S3, Google Gemini Multimodal e YouTube atrás de contratos agnósticos na camada `Semantic`, evitando acoplamento direto de provedores nos contextos core.
- **Curadoria ↔ Estudo/Caderno ↔ Validação Ativa (Partnership):** evoluem juntos no ciclo de 4 etapas (exercício → OCR → diagnóstico → atalho Feynman) (§8).
- **Consolidação, Revisão e Lembretes (Downstream / Published Language):** projeções dirigidas por eventos (Wolverine + PostgreSQL Outbox), sem acoplamento de escrita nos contextos core (§8).

---

## 5. Fluxo de Eventos Principais

Diagrama fonte: [diagramas/eventos-principais.mermaid](diagramas/eventos-principais.mermaid)

---

## 6. Pendências (lacunas do especialista, §11)
1. **PPCs oficiais completos** (BC&T e Engenharia Aeroespacial) para carga final do seed (§11).
2. **Faixas numéricas exatas** de teto de créditos por CR/CA (conhecida apenas a faixa típica 24–32 cr) e **mínimo de créditos por quadrimestre** (§3, §11).
3. **Regra de teto de créditos livres e opções limitadas** por PPC/ano (§11).
4. **Regras do edital interno de opção de curso** (datas, vagas, pesos) (§4, §11).
5. **Origem do gabarito** dos exercícios (§8 cita conferência de gabarito, mas não define se vem da lista, IA ou aluno).
