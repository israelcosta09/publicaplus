# Linguagem Ubíqua Oficial — Publica+

> **Propósito:** vocabulário normativo único entre negócio (UFABC), design (22 telas no Penpot) e código backend **.NET (C#)** em **português (pt-BR)**.
> **Base normativa:** Especialista de Domínio (`.agent/workflows/especialista-de-dominio.md`, seções `§0`–`§11`), [context-map.md](context-map.md) e `.agent/rules/padroes-backend.md`.
> **Convenções de modelagem (.NET):**
> - **Entidades e Agregados:** sempre `class` com **Strongly Typed ID** (`record struct`, nunca `Guid`/`int`/`string` crus).
> - **Value Objects:** sempre `record struct` ou `struct`.
> - **Sem `interface` e sem métodos `private`** por padrão (requerem permissão explícita do usuário).

---

## 1. Identidade e Acesso (IAM — `Identity Broker`)

| Termo Oficial (pt-BR) | Nome em Código (.NET / C#) | Tipo | Definição Normativa | Termos a Evitar |
|---|---|---|---|---|
| **Conta Autenticada** | `class ContaAutenticada` (`ContaAutenticadaId`) | Agregado | Identidade do estudante provida exclusivamente via OIDC (Google, Apple ou Microsoft Entra ID), trazendo nome e foto, sem senha local (§9). | Usuário com senha, Login local |
| **Provedor OIDC** | `enum ProvedorOIDC` | Enum | Provedor externo de identidade suportado: `Google`, `Apple`, `EntraId` (§9). | Rede social, OAuth genérico |
| **Perfil Conectado** | `readonly record struct PerfilConectado` | Value Object | Dados exibidos do provedor OIDC (nome, e-mail e foto) e propagados como claims no JWT final (sem Token Exchange) (§9). | Conta, Avatar |

---

## 2. Catálogo Curricular (`CatalogoCurricular.Service`)

| Termo Oficial (pt-BR) | Nome em Código (.NET / C#) | Tipo | Definição Normativa | Termos a Evitar |
|---|---|---|---|---|
| **PPC (Projeto Pedagógico de Curso)** | `class CursoPPC` (`CursoPPCId`) | Agregado | Estrutura curricular oficial de um curso/ano (ex.: `BCT 2022 - 2023.1`, EAERO), global e somente leitura no seed (§6, §9, §10). | Grade fixa, Currículo do aluno |
| **Disciplina do Catálogo** | `class DisciplinaCatalogo` (`DisciplinaCatalogoId`) | Agregado | Definição canônica da disciplina no seed UFABC com código, nome, créditos `T-P-E-I` e ofertas (§5, §7). | Matéria solta |
| **T-P-E-I** | `readonly record struct TPEI` | Value Object (Shared Kernel) | Schema canônico de créditos em 4 números: Teoria (`T`), Prática (`P`), Extensão (`E`) e Estudo Individual (`I`). Legado `T-P-I` equivale a `E = 0`. 1 crédito = 12h (§5, §9, §10). | Carga horária, Créditos simples |
| **Categoria Curricular** | `enum CategoriaCurricular` | Enum (Shared Kernel) | Classificação do componente no PPC: `OBR` (Obrigatória), `OL` (Opção Limitada), `LIV` / `OF` (Opção Livre), `ATC` (Atividade Complementar/Extensionista) (§5, §7, §9). | Tipo de matéria, Grupo |
| **Classificação por Curso** | `readonly record struct ClassificacaoPorCurso` | Value Object | Mapeamento `SIGLA - Curso (OBR\|OL\|OF)` que fundamenta o aproveitamento automático de créditos entre BI e curso específico (§4, §7). | Vínculo da disciplina |
| **Oferta por Quadrimestre** | `readonly record struct OfertaPorQuadrimestre` | Value Object | Disponibilidade da disciplina no 1º, 2º e 3º quadrimestre letivo do ano (§7). | Calendário, Turma aberta |
| **Prioridade de Realocação** | `readonly record struct PrioridadeRealocacao` | Value Object | Grau de deslocabilidade de 1 a 4 (padrão `2`; `4` = não deslocável) usado pelo motor de realocação em cadeia (§7). | Peso da matéria, Urgência |

---

## 3. Planejamento de Integralização (`PlanejamentoIntegralizacao.Service`)

| Termo Oficial (pt-BR) | Nome em Código (.NET / C#) | Tipo | Definição Normativa | Termos a Evitar |
|---|---|---|---|---|
| **Bacharelado Interdisciplinar (BI)** | `enum BachareladoInterdisciplinar` | Enum | Curso de ingresso obrigatório na UFABC: `BCT` (BC&T) ou `BCH` (BC&H) (§4, §9). | Graduação inicial, Ciclo básico |
| **Curso Específico** | `readonly record struct CursoEspecifico` | Value Object | Formação pós-BI escolhida pelo aluno (ex.: Engenharia Aeroespacial, Economia) (§4, §9). | Curso principal, Habilitação |
| **Importação Histórico SIGAA** | `class ImportacaoHistoricoSIGAA` (`ImportacaoHistoricoId`) | Agregado | Processo de ingestão do PDF oficial do SIGAA (RG, CPF, nascimento e matrícula descartados por LGPD) ou fluxo manual (Estado Vazio) (§9). | Boletim, Extrato de notas |
| **Convalidação** | `readonly record struct Convalidacao` | Value Object | Equivalência de código entre versões de currículo (ex.: `BCS0001-25` cumprido via `BCS0001-15`) (§9). | Aproveitamento manual |
| **Situação SIGAA** | `enum SituacaoSIGAA` | Enum | Status oficial do componente no histórico (`APR`, `APRN`, `CANC`, `DISP`, `MATR`, `REC`, `REP`, `REPF`, `REPMF`, `REPN`, `REPNF`, `TRANC`, `TRANS`, `INCORP`, `CUMP`) (§9). | Status da matéria |
| **Plano de Formação** | `class PlanoDeFormacao` (`PlanoDeFormacaoId`) | Agregado | Matriz Curricular personalizada com metas (`108 cr` BC&T + `202 cr` Eng. Aeroespacial = `310 cr`) e progresso por `T + P + E` (§5, §7, §10). | Grade horária, Cronograma |
| **Quadrimestre** | `readonly record struct Quadrimestre` | Value Object | Período letivo `AAAA.P` (`P` em `1..3`, rolando o ano após `.3`), limitado pelo teto de créditos (§3, §7). | Semestre, Período |
| **Slot de Disciplina** | `class SlotDisciplina` (`SlotDisciplinaId`) | Entidade | Posição de uma disciplina planejada/cursada em um quadrimestre da matriz, com status e conceito (§7). | Card da grade, Matrícula |
| **Status de Slot** | `enum StatusSlot` | Enum | Estado operacional na matriz: `Planejada`, `Concluida`, `Reprovada`, `Cancelada` (§7). | Situação final |
| **Realocação em Cadeia** | `class MotorRealocacaoEmCadeia` | Serviço de Domínio | Move disciplina `Reprovada`/`Cancelada` ao próximo quadrimestre ofertado, deslocando `Planejadas` de prioridade `< 4` (profundidade máx. 25) e criando novo quadrimestre se necessário (§7). | Reagendamento |
| **Histórico de Ajustes** | `class HistoricoDeAjustes` (`HistoricoDeAjustesId`) | Agregado | Log auditável de realocações e reversões com pilha LIFO (até 20 transações) (§7). | Undo simples |
| **Conceito Acadêmico** | `enum ConceitoAcademico` | Enum | Nota oficial UFABC: `A=4`, `B=3`, `C=2`, `D=1`, `F=0`, `O=0` (<75% frequência); `E`, `T` e `I` ignorados nas médias (§1, §2). | Nota numérica, Menção |
| **Boletim de Coeficientes** | `class BoletimDeCoeficientes` (`BoletimDeCoeficientesId`) | Agregado | Consolida `CoeficienteCR`, `CoeficienteCA`, `CoeficienteCP` (`readonly record struct`), transbordamento `OL → LIV` e coeficientes SIGAA (`IK`, `CAIK`, etc.) (§1, §5, §9). | Média geral, IRA |

---

## 4. Curadoria de Planos e Listas (`CuradoriaPlanosListas.Service`)

| Termo Oficial (pt-BR) | Nome em Código (.NET / C#) | Tipo | Definição Normativa | Termos a Evitar |
|---|---|---|---|---|
| **Disciplina do Aluno** | `class DisciplinaDoAluno` (`DisciplinaDoAlunoId`) | Agregado | Instância de estudo criada no fluxo `Nova Matéria` para o quadrimestre atual ou próximo imediato (§9). | Matéria, Cadeira |
| **Plano de Ensino** | `class PlanoDeEnsino` (`PlanoDeEnsinoId`) | Agregado | Documento da ementa/cronograma obtido via busca automática por IA ou upload de PDF, versionado por período letivo (§9). | Ementa solta, Programa |
| **Conceito (Taxonomia)** | `class Conceito` (`ConceitoId`) | Entidade | Tópico curricular da ementa que organiza exercícios, anotações, vídeos e nós do mapa mental (§8, §9). | Tag, Assunto solto |
| **Taxonomia de Conceitos** | `class TaxonomiaDeConceitos` (`TaxonomiaDeConceitosId`) | Agregado | Lista/árvore ordenada de conceitos sugerida pela IA e curada (adicionada, editada ou excluída) pelo aluno antes de criar o caderno (§9). | Índice, Sumário |
| **Lista de Exercícios** | `class ListaDeExercicios` (`ListaDeExerciciosId`) | Agregado | Conjunto de exercícios do professor versionado por período letivo, agrupado por conceito (§8, §9). | Tarefa, Prova |
| **Gabarito** | `readonly record struct Gabarito` | Value Object | Referência de resposta/resolução usada na conferência junto ao diagnóstico OCR (§8). | Resposta certa |

---

## 5. Estudo, Caderno e Diagnóstico (`EstudoCadernoDiagnostico.Service`)

| Termo Oficial (pt-BR) | Nome em Código (.NET / C#) | Tipo | Definição Normativa | Termos a Evitar |
|---|---|---|---|---|
| **Caderno** | `class Caderno` (`CadernoId`) | Agregado | Workspace da disciplina com folha pautada Excalidraw (Galaxy Tab S6) e toolbar de 3 botões: `Caneta` (botão lateral S Pen = borracha), `Marca-texto` e `Editor LaTeX` (§8). | Bloco de notas, Editor |
| **Resolução de Exercício** | `class ResolucaoDeExercicio` (`ResolucaoDeExercicioId`) | Agregado | Tentativa manuscrita em `Lista Guiada & OCR`, transitando de `AntesDeCorrigir` para `Corrigida` após `Corrigir com OCR` (§8). | Resposta, Entrega |
| **Passo de Resolução** | `class PassoDeResolucao` (`PassoDeResolucaoId`) | Entidade | Etapa individual extraída pelo OCR multimodal do manuscrito para validação contra o gabarito (§8). | Linha de cálculo |
| **Diagnóstico OCR** | `readonly record struct DiagnosticoOCR` | Value Object | Resultado da correção apontando a etapa exata do erro (algébrico/conceitual) com atalho direto para a Validação Ativa (Feynman) (§8). | Correção automática |

---

## 6. Validação Ativa — Método Feynman (`ValidacaoAtivaFeynman.Service`)

| Termo Oficial (pt-BR) | Nome em Código (.NET / C#) | Tipo | Definição Normativa | Termos a Evitar |
|---|---|---|---|---|
| **Tentativa Feynman** | `class TentativaFeynman` (`TentativaFeynmanId`) | Agregado | Explicação ativa de um conceito em linguagem simples, vinculada ao conceito/nó e à disciplina, combinando `Texto \| Áudio` (Web Speech API) e `Canvas de Apoio` (§8). | Resumo, Quiz, Prova oral |
| **Modo de Validação** | `enum ModoValidacaoFeynman` | Enum | `SemConsulta` (padrão; teto `Dominado`) ou `ComConsulta` (painel de revisão rápida; teto `EmRevisao`) (§8). | Com cola, Modo fácil |
| **Estado da Tentativa** | `enum EstadoTentativaFeynman` | Enum | Ciclo da tela de validação: `AntesDeAvaliar` → `Avaliado` (§8). | Rascunho, Finalizado |
| **Avaliação Feynman** | `readonly record struct AvaliacaoFeynman` | Value Object | Retorno da IA frente à ementa: pontos dominados, lacunas/jargões sem fundamento e analogia sugerida (§8). | Feedback genérico |
| **Status de Domínio** | `enum StatusDominioConceito` | Enum | Progressão pedagógica do conceito: `NaoIniciado` → `EmRevisao` → `Dominado` (§8). | Progresso, Concluído |

---

## 7. Consolidação, Revisão e Lembretes (`ConsolidacaoRevisaoLembretes.Service`)

| Termo Oficial (pt-BR) | Nome em Código (.NET / C#) | Tipo | Definição Normativa | Termos a Evitar |
|---|---|---|---|---|
| **Mapa Mental** | `class MapaMental` (`MapaMentalId`) | Agregado | Grafo dinâmico único por disciplina inteira com nós coloridos pelo `StatusDominioConceito` (§8). | Fluxograma, Diagrama |
| **Nó do Mapa Mental** | `class NoMapaMental` (`NoMapaMentalId`) | Entidade | Representação visual de um `Conceito` no mapa, ponto de entrada para anotações e `TentativaFeynman` (§8). | Bloco, Card |
| **Revisão de Prova** | `class PainelRevisaoDeProva` (`PainelRevisaoDeProvaId`) | Agregado | Visão consolidada da disciplina **fora** do conteúdo individual de cada conceito (§8). | Resumão, Simulado |
| **Lembrete** | `class Lembrete` (`LembreteId`) | Agregado | Aviso de prazo acadêmico exibido exclusivamente no Mural de Lembretes (§8). | Pop-up, Alarme |
| **Tipo de Lembrete** | `enum TipoLembrete` | Enum | Classificação oficial do prazo: `Prova`, `Revisao`, `Entrega`, `Lista` (§8). | Categoria de aviso |

---

## 8. Serviços de Plataforma / Suporte

### 8.1 Gestão de Documentos (`GestaoDocumentos.Service`)

| Termo Oficial (pt-BR) | Nome em Código (.NET / C#) | Tipo | Definição Normativa | Termos a Evitar |
|---|---|---|---|---|
| **Documento Armazenado** | `class DocumentoArmazenado` (`DocumentoId`) | Agregado | Metadado e referência segura de arquivo binário (PDF SIGAA temporário, plano de ensino, lista ou snapshot de canvas). | Arquivo genérico |
| **Armazenamento de Blobs** | `class BlobStorage` (camada `Semantic`) | Serviço Semântico | Abstração concreta agnóstica de provedor que encapsula o SDK do storage S3 sem vazar tipos do provedor. | S3Client no Domain |

### 8.2 Orquestração de IA (`OrquestracaoIA.Service`)

| Termo Oficial (pt-BR) | Nome em Código (.NET / C#) | Tipo | Definição Normativa | Termos a Evitar |
|---|---|---|---|---|
| **Solicitação de Inferência IA** | `class SolicitacaoInferenciaIA` (`SolicitacaoInferenciaId`) | Agregado | Requisição auditável de parser SIGAA (com filtro LGPD), sugestão de conceitos, OCR diagnóstico ou avaliação Feynman. | Chamada Gemini direta |
| **Provedor Multimodal IA** | `class ProvedorMultimodalIA` (camada `Semantic`) | Serviço Semântico | Wrapper concreto sobre `Microsoft.Extensions.AI` → Google Gemini Multimodal com entradas e saídas 100% agnósticas. | SDK Gemini no Domain |

### 8.3 Indexação de Videoaulas (`IndexacaoVideoaulas.Service`)

| Termo Oficial (pt-BR) | Nome em Código (.NET / C#) | Tipo | Definição Normativa | Termos a Evitar |
|---|---|---|---|---|
| **Índice de Videoaula** | `class IndiceDeVideoaula` (`IndiceDeVideoaulaId`) | Agregado | Referência a aula pública do YouTube vinculada a um conceito no painel lateral retrátil (§8, §9). | Playlist, Curso externo |
| **Marcador de Minuto** | `readonly record struct MarcadorDeMinuto` | Value Object | Timestamp exato (`Segundos`) onde o conceito é explicado no vídeo (§8, §9). | Capítulo do vídeo |
