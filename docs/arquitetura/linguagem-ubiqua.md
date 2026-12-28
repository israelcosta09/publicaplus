# Linguagem Ubíqua Oficial — Publica+

> **Propósito:** vocabulário normativo único entre negócio (UFABC), design (22 telas no Penpot) e código (Domain Model / TypeScript).
> **Base normativa:** Especialista de Domínio (`.agent/workflows/especialista-de-dominio.md`, seções `§0`–`§11`) e [context-map.md](context-map.md).

---

## 1. Identidade e Acesso (IAM)

| Termo Oficial (pt-BR) | Nome em Código (TS) | Tipo | Definição Normativa | Termos a Evitar |
|---|---|---|---|---|
| **Conta Autenticada** | `ContaAutenticada` | Agregado | Identidade do estudante provida exclusivamente via OIDC (Google, Apple ou Microsoft Entra ID), trazendo nome e foto, sem senha local (§9). | Usuário com senha, Login local, Cadastro |
| **Provedor OIDC** | `ProvedorOIDC` | Enum | Provedor externo de identidade suportado: `GOOGLE`, `APPLE`, `ENTRA_ID` (§9). | Rede social, OAuth genérico |
| **Perfil Conectado** | `PerfilConectado` | Value Object | Dados exibidos do provedor OIDC (nome, e-mail institucional/pessoal e foto) na tela de Configurações (§9). | Conta, Avatar |

---

## 2. Onboarding e Ingestão SIGAA

| Termo Oficial (pt-BR) | Nome em Código (TS) | Tipo | Definição Normativa | Termos a Evitar |
|---|---|---|---|---|
| **Bacharelado Interdisciplinar (BI)** | `BachareladoInterdisciplinar` | Enum | Curso de ingresso obrigatório na UFABC: `BCT` (BC&T) ou `BCH` (BC&H) (§4, §9). | Graduação inicial, Ciclo básico |
| **Curso Específico** | `CursoEspecifico` | Value Object | Formação pós-BI escolhida pelo aluno (ex.: Engenharia Aeroespacial, Economia), vinculada mediante edital interno (§4, §9). | Curso principal, Habilitação |
| **Histórico Escolar SIGAA** | `HistoricoSIGAA` | Entidade | Documento PDF oficial emitido pelo SIGAA contendo vínculo, coeficientes, componentes cursados/pendentes e convalidações (§9). | Boletim, Extrato de notas |
| **Parser SIGAA (ACL)** | `ParserHistoricoSIGAA` | Serviço | Camada anticorrupção (IA) que extrai apenas dados acadêmicos do PDF, ignora linhas `ENADE` (0 cr) e descarta RG, CPF, nascimento e matrícula por LGPD (§9). | Leitor de PDF, Scraper |
| **Convalidação** | `Convalidacao` | Value Object | Equivalência de código entre versões de currículo (ex.: `BCS0001-25` cumprido via `BCS0001-15`), marcando a disciplina equivalente como concluída (§9). | Aproveitamento manual, Dispensa genérica |
| **Situação SIGAA** | `SituacaoSIGAA` | Enum | Status oficial do componente no histórico (`APR`, `APRN`, `CANC`, `DISP`, `MATR`, `REC`, `REP`, `REPF`, `REPMF`, `REPN`, `REPNF`, `TRANC`, `TRANS`, `INCORP`, `CUMP`) (§9). | Status da matéria |
| **Fluxo Manual (Estado Vazio)** | `OnboardingManualConcluido` | Evento | Conclusão do onboarding sem upload de PDF, levando o aluno à Home em Estado Vazio para criar matérias via `Nova Matéria` (§9). | Pular onboarding, Modo sem dados |

---

## 3. Catálogo Acadêmico (Seed)

| Termo Oficial (pt-BR) | Nome em Código (TS) | Tipo | Definição Normativa | Termos a Evitar |
|---|---|---|---|---|
| **PPC (Projeto Pedagógico de Curso)** | `CursoPPC` | Agregado | Estrutura curricular oficial de um curso/ano (ex.: `BCT 2022 - 2023.1`, EAERO), global e somente leitura no seed (§6, §9, §10). | Grade fixa, Currículo do aluno |
| **T-P-E-I** | `TPEI` | Value Object (Shared Kernel) | Schema canônico de créditos em 4 números: Teoria (`T`), Prática (`P`), Extensão (`E`) e Estudo Individual (`I`). Entrada legada `T-P-I` equivale a `E = 0`. 1 crédito = 12h (§5, §9, §10). | Carga horária, Créditos simples |
| **Categoria Curricular** | `CategoriaCurricular` | Enum (Shared Kernel) | Classificação do componente no PPC: `OBR` (Obrigatória), `OL` (Opção Limitada), `LIV` / `OF` (Opção Livre), `ATC` (Atividade Complementar/Extensionista) (§5, §7, §9). | Tipo de matéria, Grupo |
| **Classificação por Curso** | `ClassificacaoPorCurso` | Value Object | Mapeamento no formato `SIGLA - Curso (OBR\|OL\|OF)` que fundamenta o aproveitamento automático de créditos entre BI e curso específico (§4, §7). | Vínculo da disciplina |
| **Oferta por Quadrimestre** | `OfertaPorQuadrimestre` | Value Object | Indicação de disponibilidade da disciplina no 1º, 2º e 3º quadrimestre letivo do ano (`Sim`/`Não`) (§7). | Calendário, Turma aberta |
| **Prioridade de Realocação** | `PrioridadeRealocacao` | Value Object | Grau de deslocabilidade de 1 a 4 (padrão `2`; `4` = não deslocável) usado pelo motor de realocação em cadeia (§7). | Peso da matéria, Urgência |

---

## 4. Formação do Aluno

| Termo Oficial (pt-BR) | Nome em Código (TS) | Tipo | Definição Normativa | Termos a Evitar |
|---|---|---|---|---|
| **Plano de Formação** | `PlanoDeFormacao` | Agregado | Matriz Curricular personalizada do aluno com metas de integralização (`108 cr` BC&T + `202 cr` Eng. Aeroespacial = `310 cr`) e progresso por `T + P + E` (§5, §7, §10). | Grade horária, Cronograma |
| **Quadrimestre** | `Quadrimestre` | Entidade | Período letivo identificado por `AAAA.P` (`P` em `1..3`, rolando o ano após `.3`), cujo limite real é o teto de créditos (não os 6 slots visuais da planilha) (§3, §7). | Semestre, Período |
| **Slot de Disciplina** | `SlotDisciplina` | Entidade | Posição de uma disciplina planejada/cursada em um quadrimestre da matriz, com status e nota (§7). | Card da grade, Matrícula |
| **Status de Slot** | `StatusSlot` | Enum | Estado operacional na matriz: `PLANEJADA`, `CONCLUIDA`, `REPROVADA`, `CANCELADA` (§7). | Situação final |
| **Realocação em Cadeia** | `RealocarDisciplinaEmCadeia` | Serviço | Algoritmo que move disciplina `REPROVADA`/`CANCELADA` ao próximo quadrimestre ofertado, deslocando disciplinas `PLANEJADAS` de menor prioridade (`< 4`, profundidade máx. 25) e criando novo quadrimestre se necessário (§7). | Reagendamento, Mover matéria |
| **Histórico de Ajustes** | `HistoricoDeAjustes` | Agregado | Log auditável de realocações e reversões com pilha de desfazer LIFO (até 20 transações), que desfaz posteriores e reaplica reprovações vigentes (§7). | Log de alterações, Undo simples |
| **DisciplinaRealocada** | `DisciplinaRealocada` | Evento | Evento emitido quando uma realocação em cadeia é confirmada após o preview em `Lançar Nota e Realocação` (§7). | MateriaMovida |

---

## 5. Desempenho Acadêmico

| Termo Oficial (pt-BR) | Nome em Código (TS) | Tipo | Definição Normativa | Termos a Evitar |
|---|---|---|---|---|
| **Conceito Acadêmico** | `ConceitoAcademico` | Enum | Nota oficial UFABC com pesos: `A=4`, `B=3`, `C=2`, `D=1`, `F=0`, `O=0` (reprovação por falta <75%). `E`, `T` e `I` são ignorados nas médias (§1, §2). | Nota numérica, Menção |
| **CR (Coeficiente de Rendimento)** | `CoeficienteCR` | Value Object | Média ponderada `Σ(nota × créd_TP) / Σ(créd_TP_cursados)`, incluindo reprovações `F` e `O` (§1). | Média geral, IRA |
| **CA (Coeficiente de Aproveitamento)** | `CoeficienteCA` | Value Object | Média ponderada `Σ(melhor_nota × créd_TP) / Σ(créd_TP_únicos)`, considerando apenas a maior nota de cada disciplina (§1). | Média aprovada |
| **CP (Coeficiente de Progressão)** | `CoeficienteCP` | Value Object | Razão `(créd_OBR + créd_OL + créd_LIV_até_teto) / total_créd_PPC` (máx. `1,0`), sempre calculada por `T + P + E` (§1, §5). | Percentual de curso |
| **Transbordamento de Créditos** | `TransbordamentoDeCreditos` | Serviço | Regra pela qual créditos excedentes de `OL` migram para `LIV`; créditos `LIV` acima do teto do PPC não somam no `CP` (§5). | Excesso de créditos |
| **CoeficientesRecalculados** | `CoeficientesRecalculados` | Evento | Evento disparado após alteração de status/nota na Formação com os novos valores de `CR`, `CA` e `CP` (§1). | NotasAtualizadas |

---

## 6. Disciplina e Plano de Ensino

| Termo Oficial (pt-BR) | Nome em Código (TS) | Tipo | Definição Normativa | Termos a Evitar |
|---|---|---|---|---|
| **Disciplina do Aluno** | `DisciplinaDoAluno` | Agregado | Instância de estudo criada no fluxo `Nova Matéria` para o quadrimestre atual ou próximo imediato, vinculada ao catálogo (§9). | Matéria, Cadeira |
| **Plano de Ensino** | `PlanoDeEnsino` | Agregado | Documento da ementa/cronograma obtido via busca automática por IA ou upload de PDF, versionado por período letivo (§9). | Ementa solta, Programa |
| **Curadoria de Conceitos** | `CuradoriaDeConceitos` | Serviço | Etapa do fluxo `Nova Matéria` em que o aluno adiciona, edita ou exclui conceitos sobre a base gerada pela IA antes de criar o caderno (§9). | Edição de tags |
| **PlanoDeEnsinoRegistrado** | `PlanoDeEnsinoRegistrado` | Evento | Evento emitido quando o plano é salvo e os conceitos iniciais curados estão prontos para o caderno (§9). | MateriaCriada |

---

## 7. Listas e Conceitos

| Termo Oficial (pt-BR) | Nome em Código (TS) | Tipo | Definição Normativa | Termos a Evitar |
|---|---|---|---|---|
| **Conceito (Taxonomia)** | `Conceito` | Entidade | Tópico curricular da ementa (ex.: *Derivadas Parciais*, *Multiplicadores de Lagrange*) que organiza exercícios, anotações, vídeos e nós do mapa (§8, §9). | Tag, Capítulo, Assunto solto |
| **Taxonomia de Conceitos** | `TaxonomiaDeConceitos` | Agregado | Árvore/lista ordenada de conceitos sugerida pela IA a partir da ementa e validada, mesclada ou renomeada pelo aluno (§9). | Índice, Sumário |
| **Lista de Exercícios** | `ListaDeExercicios` | Agregado | Conjunto de exercícios do professor (automático ou upload), versionado por período letivo, com itens agrupados por conceito (§8, §9). | Tarefa, Prova |
| **Gabarito** | `Gabarito` | Value Object | Referência de resposta/resolução usada para conferência junto ao diagnóstico OCR (§8). | Resposta certa |

---

## 8. Caderno e Diagnóstico

| Termo Oficial (pt-BR) | Nome em Código (TS) | Tipo | Definição Normativa | Termos a Evitar |
|---|---|---|---|---|
| **Caderno** | `Caderno` | Agregado | Workspace da disciplina com folha pautada otimizada para stylus (Galaxy Tab S6) e toolbar enxuta de 3 botões: `Caneta` (botão lateral S Pen = borracha), `Marca-texto` e `Editor LaTeX` (§8). | Bloco de notas, Editor |
| **Resolução de Exercício** | `ResolucaoDeExercicio` | Agregado | Tentativa manuscrita do aluno em `Lista Guiada & OCR`, transitando de `Antes de Corrigir` para `Corrigida` após acionamento de `Corrigir com OCR` (§8). | Resposta, Entrega |
| **Passo de Resolução** | `PassoDeResolucao` | Entidade | Etapa individual extraída pelo OCR matemático do manuscrito do aluno para validação contra o gabarito (§8). | Linha de cálculo |
| **Diagnóstico OCR** | `DiagnosticoOCR` | Value Object | Resultado da correção apontando a etapa exata do erro (algébrico/conceitual) e oferecendo atalho direto para a Validação Ativa (Feynman) (§8). | Correção automática, Nota do exercício |
| **DiagnosticoOCRGerado** | `DiagnosticoOCRGerado` | Evento | Evento emitido após a leitura OCR e análise dos passos de resolução (§8). | ExercicioCorrigido |

---

## 9. Validação Ativa (Método Feynman)

| Termo Oficial (pt-BR) | Nome em Código (TS) | Tipo | Definição Normativa | Termos a Evitar |
|---|---|---|---|---|
| **Tentativa Feynman** | `TentativaFeynman` | Agregado | Registro de explicação ativa de um conceito em linguagem simples, vinculada ao conceito/nó e à disciplina, combinando entrada `Texto \| Áudio` (transcrito) e `Canvas de Apoio` sempre visível (§8). | Resumo, Quiz, Prova oral |
| **Modo de Validação** | `ModoValidacaoFeynman` | Enum | `SEM_CONSULTA` (padrão; permite atingir status `DOMINADO`) ou `COM_CONSULTA` (abre painel de revisão rápida em camada separada; limita avanço ao teto `EM_REVISAO`) (§8). | Com cola, Modo fácil |
| **Estado da Tentativa** | `EstadoTentativaFeynman` | Enum | Ciclo da tela de validação: `ANTES_DE_AVALIAR` → `AVALIADO` (§8). | Rascunho, Finalizado |
| **Avaliação Feynman** | `AvaliacaoFeynman` | Value Object | Retorno da IA frente à ementa contendo: pontos dominados, lacunas/jargões sem fundamento e analogia sugerida (§8). | Feedback genérico, Nota |
| **Status de Domínio** | `StatusDominioConceito` | Enum | Progressão pedagógica do conceito: `NAO_INICIADO` → `EM_REVISAO` → `DOMINADO` (§8). | Progresso, Concluído |
| **StatusDominioAtualizado** | `StatusDominioAtualizado` | Evento | Evento emitido após avaliação Feynman que recolore o nó correspondente no Mapa Mental (§8). | ConceitoConcluido |

---

## 10. Videoaulas

| Termo Oficial (pt-BR) | Nome em Código (TS) | Tipo | Definição Normativa | Termos a Evitar |
|---|---|---|---|---|
| **Índice de Videoaula** | `IndiceDeVideoaula` | Agregado | Referência a aula pública do YouTube vinculada a um conceito, exibida no painel lateral retrátil em `Anotações & Vídeo` (§8, §9). | Playlist, Curso externo |
| **Marcador de Minuto** | `MarcadorDeMinuto` | Value Object | Timestamp exato (`segundos`) onde o conceito é explicado no vídeo (§8, §9). | Capítulo do vídeo |

---

## 11. Mapa Mental e Revisão de Prova

| Termo Oficial (pt-BR) | Nome em Código (TS) | Tipo | Definição Normativa | Termos a Evitar |
|---|---|---|---|---|
| **Mapa Mental** | `MapaMental` | Agregado | Grafo dinâmico único por disciplina inteira, gerável/atualizável sob demanda, com nós coloridos pelo `StatusDominioConceito` (§8). | Fluxograma, Diagrama |
| **Nó do Mapa Mental** | `NoMapaMental` | Entidade | Representação visual de um `Conceito` no mapa, servindo como ponto de entrada para anotações e `TentativaFeynman` (§8). | Bloco, Card |
| **Revisão de Prova** | `PainelRevisaoDeProva` | Agregado | Visão consolidada da disciplina **fora** do conteúdo individual de cada conceito, integrando anotações, exercícios resolvidos e lacunas para revisão pré-prova (§8). | Resumão, Simulado |

---

## 12. Mural de Lembretes

| Termo Oficial (pt-BR) | Nome em Código (TS) | Tipo | Definição Normativa | Termos a Evitar |
|---|---|---|---|---|
| **Lembrete** | `Lembrete` | Agregado | Aviso de prazo acadêmico (título, data, tipo, disciplina vinculada e descrição) exibido exclusivamente no Mural de Lembretes, nunca sobrepondo telas de estudo (§8). | Notificação pop-up, Alarme, Tarefa |
| **Tipo de Lembrete** | `TipoLembrete` | Enum | Classificação oficial do prazo no mural: `PROVA`, `REVISAO`, `ENTREGA`, `LISTA` (§8). | Categoria de aviso |
