# Context Map — Publica+ (Arquitetura DDD)

> **Alinhamento:** UI definitiva (22 telas no Penpot) e regras normativas do Especialista de Domínio (`.agent/workflows/especialista-de-dominio.md`, seções `§0`–`§11`).
> **Glossário oficial:** ver [linguagem-ubiqua.md](linguagem-ubiqua.md).

## 1. Classificação de Subdomínios

| Tipo | Subdomínio | Bounded Context | Justificativa |
|---|---|---|---|
| **Core** | Sistema de Formação (matriz, progresso e realocação em cadeia) | Formação do Aluno | Regras complexas de realocação em cadeia, prioridades, LIFO e metas `108 / 202 / 310 cr` (§5, §7, §10) |
| **Core** | Estudo guiado por listas e conceitos | Listas e Conceitos | Fluxo estruturado de listas agrupadas por conceito e preparação para diagnóstico (§8, §9) |
| **Core** | Caderno digital e diagnóstico de resolução (OCR) | Caderno e Diagnóstico | Folha pautada para tablet (toolbar 3 botões) + OCR passo a passo sobre manuscrito (§8) |
| **Core** | Validação ativa de domínio (Método Feynman) | Validação Ativa (Método Feynman) | Motor pedagógico com `Texto/Áudio + Canvas`, modos `Sem/Com consulta` e evolução de domínio (§8) |
| **Supporting** | Onboarding e ingestão do Histórico SIGAA | Onboarding e Ingestão SIGAA | Parser IA/ACL com filtro LGPD (descarta RG/CPF) + alternativa manual (Estado Vazio) (§9) |
| **Supporting** | Catálogo acadêmico UFABC (seed) | Catálogo Acadêmico | Base global somente leitura de PPCs, `T-P-E-I` e ofertas por quadrimestre (§5, §6, §7, §9, §10) |
| **Supporting** | Coeficientes acadêmicos (CR/CA/CP) | Desempenho Acadêmico | Cálculo normativo puro de coeficientes e transbordamento de créditos (§1, §5, §9) |
| **Supporting** | Disciplina do aluno e plano de ensino | Disciplina e Plano de Ensino | Fluxo `Nova Matéria`, versionamento por período e curadoria de conceitos sobre base da IA (§9) |
| **Supporting** | Videoaulas indexadas por minuto | Videoaulas | Indexação aberta do YouTube vinculada a conceitos no painel lateral retrátil (§8, §9) |
| **Supporting** | Mapa mental e revisão pré-prova | Mapa Mental e Revisão de Prova | 1 mapa por disciplina colorido pelo status Feynman + visão `Revisão de Prova` fora do conceito (§8) |
| **Supporting** | Agenda e avisos de prazos | Mural de Lembretes | Área dedicada (título, data, tipo, disciplina, descrição), isolada das telas de estudo (§8) |
| **Generic** | Autenticação OIDC | Identidade e Acesso (IAM) | Provedores prontos (Google, Apple, Microsoft Entra ID), sem e-mail/senha (§9) |

---

## 2. Bounded Contexts (12 Contextos)

### 1. Identidade e Acesso (IAM) — *Generic*
- **Propósito:** autenticar o estudante exclusivamente via OIDC (Google, Apple, Microsoft Entra ID), obtendo nome e foto sem gestão própria de senha (§9). Alimenta `Perfil Conectado (OIDC)` em Configurações.
- **Agregados principais:** `ContaAutenticada`.
- **Eventos:** `UsuarioAutenticado`, `SessaoEncerrada`.
- **Relações:** OHS / Published Language para Onboarding, Formação, Caderno e Lembretes; ACL com provedores OIDC externos.

### 2. Onboarding e Ingestão SIGAA — *Supporting*
- **Propósito:** conduzir a entrada do aluno (BI `BC&T`/`BC&H` + curso específico + quadrimestre) por dois fluxos: (a) upload do PDF do Histórico Escolar do SIGAA via parser IA/ACL (extrai vínculo, coeficientes, matérias cursadas/pendentes e convalidações, descartando RG/CPF/nascimento/matrícula por LGPD); ou (b) seleção manual (entra na Home em Estado Vazio e cria matérias via `Nova Matéria`). Garante carregamento inicial restrito ao quadrimestre atual ou próximo imediato (§9).
- **Agregados principais:** `SessaoOnboarding`, `ImportacaoHistoricoSIGAA`.
- **Eventos:** `HistoricoSIGAAImportado`, `OnboardingManualConcluido`, `CoeficientesIniciaisExtraidos`.
- **Relações:** ACL sobre o PDF do SIGAA e IA externa; Customer/Supplier upstream para Formação, Desempenho e Disciplina.

### 3. Catálogo Acadêmico — *Supporting*
- **Propósito:** manter o seed global somente leitura de cursos/PPCs, disciplinas, créditos `T-P-E-I` (legado `T-P-I` com `E=0`), categorias, classificação por curso (`OBR|OL|OF`), ofertas por quadrimestre (1º/2º/3º) e prioridades de realocação (§5, §6, §7, §9, §10).
- **Agregados principais:** `CursoPPC`, `DisciplinaCatalogo`, `GradeDeOferta`.
- **Eventos:** `CatalogoPublicado`, `OfertaAtualizada`.
- **Relações:** OHS / Published Language para Onboarding, Formação e Disciplina; **Shared Kernel** (`TPEI`, `CategoriaCurricular`) com Formação.

### 4. Formação do Aluno — *Core*
- **Propósito:** gerenciar a Matriz Curricular unificada + progresso (`108 / 202 / 310 cr`), o fluxo `Lançar Nota e Realocação` (seleção explícita da disciplina + preview de realocação em cadeia com profundidade máx. 25 e criação automática de novo quadrimestre) e o `Histórico de Ajustes` (desfazer LIFO até 20 transações com reaplicação) (§2, §3, §4, §5, §7, §10).
- **Agregados principais:** `PlanoDeFormacao`, `HistoricoDeAjustes`.
- **Eventos:** `GradeInicialMontada`, `StatusDisciplinaAlterado`, `DisciplinaRealocada`, `RealocacaoRevertida`, `QuadrimestreCriado`.
- **Relações:** Shared Kernel com Catálogo; Customer/Supplier para Desempenho; consome Onboarding e Disciplina.

### 5. Desempenho Acadêmico — *Supporting*
- **Propósito:** calcular coeficientes oficiais da UFABC (`CR`, `CA`, `CP`) a partir das notas (`A=4..F=0, O=0`, ignorando `E, T, I`) e créditos `T+P+E`, aplicando transbordamento de Opção Limitada para Livres e teto de Livres, além de expor coeficientes importados do SIGAA (`IK`, `CAIK`, `CRECE`, `CAECE`, `CPECE`, `IKECE`) (§1, §5, §9).
- **Agregados principais:** `BoletimDeCoeficientes` (serviço de domínio puro + projeção de leitura).
- **Eventos:** `CoeficientesRecalculados`.
- **Relações:** downstream Customer/Supplier de Formação e Onboarding.

### 6. Disciplina e Plano de Ensino — *Supporting*
- **Propósito:** suportar o fluxo `Nova Matéria` (vínculo ao seed UFABC, busca automática por IA ou upload do PDF do plano do professor), versionamento por período letivo e **curadoria de conceitos** (adicionar, editar ou excluir conceitos sobre a base gerada pela IA antes de criar o caderno) (§9).
- **Agregados principais:** `DisciplinaDoAluno`, `PlanoDeEnsino`.
- **Eventos:** `PlanoDeEnsinoRegistrado`, `PlanoDeEnsinoVersionado`, `ConceitosIniciaisCurados`.
- **Relações:** ACL sobre IA/web externa; Customer/Supplier para Listas e Conceitos, Formação e Mural de Lembretes.

### 7. Listas e Conceitos — *Core*
- **Propósito:** manter a taxonomia de conceitos da disciplina, ingerir e versionar listas de exercícios (automática ou upload), agrupar exercícios por conceito em ordem, gerenciar gabaritos e orquestrar o estado `Antes de Corrigir` antes da submissão ao OCR (§8, §9).
- **Agregados principais:** `TaxonomiaDeConceitos`, `ListaDeExercicios`.
- **Eventos:** `ListaRegistrada`, `TaxonomiaSugerida`, `TaxonomiaConfirmada`, `ExercicioEnviadoParaCorrecao`.
- **Relações:** **Partnership** com Caderno e Diagnóstico; Customer/Supplier para Videoaulas e Validação Ativa (Feynman); Published Language para Mapa Mental.

### 8. Caderno e Diagnóstico — *Core*
- **Propósito:** prover o workspace de `Anotações & Vídeo` (folha pautada otimizada para Galaxy Tab S6, toolbar de 3 botões: `Caneta` com botão lateral S Pen = borracha, `Marca-texto` e `Editor LaTeX`) e o fluxo de `Lista Guiada & OCR` (`Antes de Corrigir` → `Corrigir com OCR` → Diagnóstico passo a passo apontando a etapa exata do erro e oferecendo atalho para Feynman) (§8).
- **Agregados principais:** `Caderno`, `ResolucaoDeExercicio`.
- **Eventos:** `AnotacaoSalva`, `ResolucaoSubmetida`, `DiagnosticoOCRGerado`, `ErroConceitualDetectado`.
- **Relações:** **Partnership** com Listas e Conceitos e com Validação Ativa (Feynman); ACL sobre provedor de OCR; consome Videoaulas (painel lateral retrátil); publica eventos para Mapa Mental.

### 9. Validação Ativa (Método Feynman) — *Core*
- **Propósito:** operar o motor pedagógico paralelo ao exercício, acessível a qualquer momento por conceito/nó ou após erro conceitual no OCR. Suporta entrada `Texto | Áudio` (transcrito) com `Canvas de Apoio` sempre visível, transição `Antes de Avaliar` → `Avaliado`, alternância `Sem consulta` (teto `Dominado`) vs `Com consulta` (painel de revisão rápida, teto `Em revisão`), avaliação frente à ementa (pontos dominados, lacunas/jargões, analogia sugerida) e atualização do status de domínio (§8).
- **Agregados principais:** `TentativaFeynman`, `DominioDoConceito`.
- **Eventos:** `TentativaFeynmanSubmetida`, `AvaliacaoFeynmanConcluida`, `StatusDominioAtualizado`.
- **Relações:** **Partnership** com Caderno e Diagnóstico; ACL sobre IA/LLM e transcrição de áudio; publica `StatusDominioAtualizado` para Mapa Mental.

### 10. Videoaulas — *Supporting*
- **Propósito:** indexar videoaulas públicas do YouTube por conceito e marcador de minuto exato do assunto, exibidas no painel lateral retrátil dentro de `Anotações & Vídeo` (§8, §9).
- **Agregados principais:** `IndiceDeVideoaula`.
- **Eventos:** `VideoIndexado`, `MarcadorDeMinutoVinculado`.
- **Relações:** ACL / Conformist sobre API/formato do YouTube; Customer/Supplier para Caderno e Mapa Mental.

### 11. Mapa Mental e Revisão de Prova — *Supporting*
- **Propósito:** manter 1 Mapa Mental dinâmico por disciplina inteira (nós coloridos pelo status Feynman: `Não iniciado` → `Em revisão` → `Dominado`) e a visão consolidada de **Revisão de Prova** (fora do conteúdo individual de cada conceito), agregando anotações, exercícios resolvidos e lacunas (§8).
- **Agregados principais:** `MapaMental`, `PainelRevisaoDeProva`.
- **Eventos:** `MapaMentalAtualizado`, `RevisaoDeProvaConsolidada`.
- **Relações:** consumidor downstream (Published Language / Conformist-leve) de Caderno, Listas, Disciplina, Validação Ativa (Feynman) e Videoaulas.

### 12. Mural de Lembretes — *Supporting*
- **Propósito:** centralizar prazos e avisos acadêmicos (título, data, tipo `Prova | Revisão | Entrega | Lista`, disciplina vinculada e descrição) em área dedicada, nunca sobrepondo o conteúdo das telas de estudo (§8).
- **Agregados principais:** `Lembrete`.
- **Eventos:** `LembreteRegistrado`, `LembreteConcluido`, `LembreteRemovido`.
- **Relações:** consome Identidade (OIDC) e Disciplina (referência por ID/nome da matéria).

---

## 3. Diagrama de Context Map

Diagrama fonte: [diagramas/context-map.mermaid](diagramas/context-map.mermaid)

### Justificativa das relações
- **Catálogo → Onboarding / Formação / Disciplina (OHS / Published Language):** seed global somente leitura com contrato estável (§9, §10).
- **Shared Kernel (`TPEI`, `CategoriaCurricular`) entre Catálogo e Formação:** mantém o schema canônico `T-P-E-I` único e reduzido (§5).
- **Onboarding → Formação / Desempenho / Disciplina (Customer/Supplier):** o parser SIGAA atua como ACL (traduzindo siglas `APR`, `REPF`, `DISP`, convalidações e descartando RG/CPF) e entrega dados limpos ao núcleo (§9).
- **Listas ↔ Caderno ↔ Validação Ativa (Partnership):** evoluem juntos no ciclo de 4 etapas (exercício → OCR → diagnóstico → atalho Feynman) (§8).
- **Mapa Mental e Revisão de Prova (Downstream / Published Language):** projeção consolidada dirigida por eventos, sem acoplamento de escrita nos contextos core (§8).
- **Mural de Lembretes (Isolado):** desacoplado do workspace de estudo por requisito explícito de produto (§8).

---

## 4. Fluxo de Eventos Principais

Diagrama fonte: [diagramas/eventos-principais.mermaid](diagramas/eventos-principais.mermaid)

---

## 5. Pendências (lacunas do especialista, §11)
1. **PPCs oficiais completos** (BC&T e Engenharia Aeroespacial) para carga final do seed (§11).
2. **Faixas numéricas exatas** de teto de créditos por CR/CA (conhecida apenas a faixa típica 24–32 cr) e **mínimo de créditos por quadrimestre** (§3, §11).
3. **Regra de teto de créditos livres e opções limitadas** por PPC/ano (§11).
4. **Regras do edital interno de opção de curso** (datas, vagas, pesos) (§4, §11).
5. **Origem do gabarito** dos exercícios (§8 cita conferência de gabarito, mas não define se vem da lista, IA ou aluno).

## 6. Decisões para aprovação do usuário
1. Aprovar os **12 Bounded Contexts** (4 Core, 7 Supporting, 1 Generic) e a separação de **Validação Ativa (Feynman)** e **Onboarding/SIGAA** como contextos próprios.
2. Confirmar **monólito modular** (1 módulo por Bounded Context no mesmo repositório) para o MVP em vez de microsserviços.
3. Confirmar o provedor de **OCR matemático** e o provedor de **transcrição de áudio** (Feynman) a serem encapsulados pelas ACLs.
4. Definir a política de origem/validação do **gabarito** para o fluxo `Lista Guiada & OCR`.
