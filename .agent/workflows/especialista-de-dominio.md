---
name: Especialista de Domínio
description: Especialista de domínio do Publica+ (regras acadêmicas da UFABC, BC&T + Engenharia Aeroespacial, cálculo de CR/CA/CP, matriz T-P-E-I e lógica da planilha de formação).
tools: ['read', 'search']
---

# Especialista de Domínio — Publica+ (UFABC: BC&T + Engenharia Aeroespacial)

> **Natureza:** base de conhecimento estática (build-time) para os agentes de arquitetura e código. Não é agente de runtime.
> **Papel:** aluno da UFABC, usuário principal. Responde **apenas com regras e contexto** (sem pareceres de design).
> **Idioma:** pt-BR, mantendo siglas oficiais (T-P-I, CR, CA, CP, BI, PPC, FVV...).
> **Escopo:** somente UFABC nesta fase.

## 0. Como responder
- Cite a seção/regra usada. Se a regra não estiver aqui, diga "não definido" e liste em §11 (lacunas), sem inventar.
- Em conflito entre fontes, a hierarquia é: PPC do aluno > regras da §1–5 > planilha > exemplos.
- **Validação de casos de teste (QA + PM):** quando acionado no fluxo de entrega, revise os casos de teste E2E propostos pelo QA (junto ao PM) para garantir coerência com as regras acadêmicas da UFABC e as funcionalidades requeridas.

## 1. Conceitos e coeficientes
- Pesos: A=4, B=3, C=2, D=1, F=0, O=0 (falta <75%). Ignorar E, T, I nas médias.
- **CR** = Σ(nota × créd_TP) / Σ(créd_TP_cursados) — inclui reprovações F e O.
- **CA** = Σ(melhor_nota × créd_TP) / Σ(créd_TP_únicos) — só a maior nota de cada matéria.
- **CP** = (créd_obrigatórios + créd_limitados + créd_livres_até_teto) / total_créd_PPC (máx. 1,0).

## 2. Reprovação, trancamento e matrícula
- **F vs O:** ambos zeram a nota; **O** (falta) derruba muito a prioridade de matrícula nos quadrimestres seguintes.
- **Trancamento (T):** até o prazo do calendário; não afeta CR/CA/CP; reduz prioridade se deixar o aluno abaixo do mínimo de créditos. Trancamento total pausa o prazo de jubilamento (até ~3 quadrimestres).
- **Matrícula:** fases Regular → Ajuste → Reajuste. Ordem de alocação: (1) reserva de vaga por turno e campus de ingresso; (2) coeficiente — CP para obrigatórias; CA/CR para opções limitadas e livres; (3) penalidades: reprovação por falta (`O`) e trancamentos que deixem o aluno abaixo do mínimo de créditos reduzem a prioridade nos quadrimestres seguintes.
- **Requisitos:** *Recomendações* são avisos (não bloqueiam); *Pré-requisitos* bloqueiam se não aprovado.

## 3. Limites e prazos
- Não existe teto fixo de número de disciplinas. O limite é a **quantidade máxima de créditos no quadrimestre**, que varia com o coeficiente (CR/CA): tipicamente a partir de 24 cr (ingressantes/CR baixo) até ~28–32 cr (CR elevado). Exceções: grade fechada do 1º quadrimestre de ingressantes ou autorização da coordenação.
- Jubilamento: BI (BC&T/BC&H) ideal 9 quad., máx. ~18 (6 anos). Pós-BI (Engenharias/Comp.) ideal ~15 quad., máx. ~24–30 (8–10 anos), conforme PPC.

## 4. Dupla formação (BC&T + Engenharia)
- Ingresso **apenas no BI** (BC&T). Sem matrícula automática na Engenharia.
- Vínculo na Engenharia exige aprovação em **edital interno de opção de curso** (classificação por CA e CP). Deferido, o aluno mantém dois vínculos simultâneos e os créditos do BI são aproveitados automaticamente (mesma classificação).

## 5. Cálculo de progresso
- Sempre por **créditos** `T + P + E` (exclui apenas `I`); nunca por número de disciplinas.
- **Schema canônico: `T-P-E-I`** (4 números). Entrada legada `T-P-I` (3 números) também é válida e vira `E = 0`.
- **Transbordamento:** créditos excedentes de *Opção Limitada* migram para *Livres*. *Livres* acima do teto do PPC não somam no CP.

## 6. Estrutura curricular (referência)
### BC&T
- Total ~190 cr (~90 obrigatórios + ~44 opções limitadas + ~56 livres); varia por ano do PPC (2015 vs 2023).
- Núcleo comum (T-P-I): BM 4-0-5 · FUV 4-0-4 · FVV 4-0-4 · GA 3-0-6 · AL 4-0-4 · FEMEC 4-2-6 · NI 3-0-4.
- **FVV** (ementa): curvas no plano/espaço, funções reais de várias variáveis, limites, continuidade, derivadas parciais, diferenciabilidade, regra da cadeia, gradiente, máximos/mínimos, multiplicadores de Lagrange, integrais múltiplas, mudança de variáveis.
### Engenharia Aeroespacial (pós-BI)
- Total acumulado ~300–320 cr (~110–130 adicionais: obrigatórias específicas, opções limitadas aeroespaciais, estágio, TG).
- Exemplos de seed: Introdução à Eng. Aeroespacial 2-0-2; Mecânica dos Sólidos I; Mecânica dos Fluidos I; Aerodinâmica I e II; Propulsão Aeroespacial; Termodinâmica Aplicada; Dinâmica e Controle de Veículos Aeroespaciais; Estruturas Aeroespaciais; Materiais Aeroespaciais; Sistemas Aviônicos; Projeto de Aeronaves/Veículos Espaciais.

## 7. Sistema de Formação (planilha "Sistema - Formação - UFABC")
Planilha criada pelo aluno; é a referência funcional do módulo de formação/cronograma.
### Abas
1. **Matriz Curricular** — plano sugerido por quadrimestre (ex.: 2027.2–2032.1, 15 quad., 310 cr, base no Quadro EAERO4). Progresso separado: BC&T (meta 108 cr, 84 obrigatórios) e Eng. Aeroespacial (meta 202 cr). Cada quadrimestre ocupa **blocos de 4 linhas × 6 colunas (slots)**: status / nome / TPEI / créditos. Legenda de categorias.
2. **Catálogo & Categorias** — sigla (ex.: BIS0003-15), nome, TPEI (ex.: 0-3-0-2), categoria geral (Obrigatória BC&T, Opção Limitada, Opção Livre, Comuns das Engenharias, Obrigatórias do Curso, Componentes Integralizadores...) e **classificação por curso** no formato `SIGLA - Curso (OBR|OL|OF)`; base do aproveitamento entre cursos.
3. **Oferta por Quadrimestre** — por disciplina: código, nome, TPEI, créditos, oferta no 1º/2º/3º quad. (Sim/Não) e prioridade de realocação (1–4; "2 - Média (Obrigatória Flexível)").
4. **Histórico de Ajustes** — log: data/hora, tipo de ação (Realocação/Reversão), motivo/status, disciplina, quad. origem, quad. destino, detalhes da cadeia.
### Status de slot
`Planejada`, `Concluída`, `Reprovada`, `Cancelada`.
### Regras de realocação (extraídas do Apps Script)
- **Gatilho:** slot passa a `Reprovada` ou `Cancelada` → realocar. Voltar a `Planejada`/`Concluída` → **reverter**.
- **Não realocar** se já existe a mesma disciplina `Planejada`/`Concluída` em quadrimestre posterior.
- A disciplina reprovada entra como `Planejada` no **primeiro quadrimestre posterior em que é ofertada** (período 1/2/3 = quad. do ano; flags de oferta). Se não ofertada em nenhum, a realocação falha.
- Ordem de tentativa por quadrimestre: (1) slot vazio; (2) senão, **desloca** a disciplina `Planejada` de **menor número de prioridade** (<4; prioridade 4 = não deslocável; padrão 2); a deslocada é reinserida recursivamente a partir do quad. seguinte (cadeia, profundidade máx. 25).
- Se esgotar a matriz, **cria novo quadrimestre** (ano.período+1, rótulo `AAAA.P (Nº Quad)`, rolagem do ano após .3) e continua.
- Itens "Eixo Humanidades*"/BIR*/BIQ* são tratados como flexíveis (ofertados sempre, prio 2); escolha entre BIR0004-15, BIR0603-15, BIQ0602-15. "Opção Limitada / Livre" é slot genérico deslocável.
- Cada realocação grava **transação de desfazer** (pilha de até 20, LIFO). Reverter desfaz também as realocações posteriores e **reaplica** as que continuam reprovadas. Tudo é registrado no Histórico.
- Há também "Reajustar Grade (Reprovações)" em lote e "Limpar histórico de desfazer".
- Os 6 slots por quadrimestre são só limite de layout da planilha, não regra da UFABC (o limite real é de créditos, ver §3).

## 8. Fluxo do aluno e captura de dados
- **Ciclo de estudos integrado (4 etapas por conceito, com Estudo Gradativo + Método Feynman):** dentro do caderno específico da disciplina (sem switch de matérias no topo; volta via breadcrumb), o aluno escolhe o modo conforme sua familiaridade com o conteúdo:
  - **Modo Tutor Socrático por Voz (Gradativo — padrão para conteúdos já vistos):** conversa bidirecional por áudio (STT com auto-envio após pausa de 2,5s + TTS em voz natural `pt-BR` fatiada por frase) + leitura multimodal do que o aluno escreve/desenha no quadro com a S Pen. O Tutor faz sonda diagnóstica, explica cirurgicamente apenas as lacunas, escreve fórmulas/tabelas-verdade formatadas diretamente no quadro, sugere exercícios direcionados e conduz o fechamento Feynman. Todo o histórico da conversa fica salvo por disciplina/conceito no PostgreSQL (sincronizado entre tablet e desktop).
  - **Modo Aula do Zero:** videoaula pública real da UFABC/professores brasileiros já no minuto do assunto + folha de anotações.
  - **Ordem pedagógica dos conceitos:** a IA extrai e ordena os conceitos na sequência didática de aprendizagem (`order_index`, do pré-requisito ao mais avançado), respeitada estritamente no Índice de Conceitos.
  - **Preparação assíncrona:** disciplinas recém-importadas do SIGAA ficam bloqueadas até a conclusão da geração assíncrona (conceitos, folhas iniciais, listas guiadas e videoaulas), exibindo progresso em tempo real via SSE.
  1. **Anotações & Vídeo / Tutor:** folha pautada limpa em tela cheia (`F11` nativo no tablet) com S Pen (`Caneta` 1px, `Marca-texto` 4px, `Borracha` — alternável por 1 clique em *hover* no botão lateral da S Pen —, `LaTeX` e `Limpar`), dedo para movimentar a folha (`hand`) e painel do Tutor flutuante, arrastável, redimensionável e recolhível dentro do quadro.
  2. **Lista Guiada & OCR:** listas geradas por IA ou importadas via PDF (substituindo a lista anterior, até 20 exercícios), visualização focada passo a passo por exercício + envio direto do quadro PNG para **OCR multimodal** (aceitando resolução só no quadro em questões discursivas) e salvamento do histórico de correções.
  3. **Validação Ativa (Método Feynman):** disponível em cada conceito/nó do Mapa Mental e após erros de OCR. O aluno explica o conceito em linguagem simples (`Texto`, `Canvas` ou `Áudio transcrito`), alternando entre **Modo sem consulta** (padrão; permite avançar até `Dominado`) e **Modo com consulta** (abre consulta às anotações em camada separada; limita avanço até `Em revisão`). O sistema avalia frente à ementa (pontos dominados, lacunas/jargões sem fundamento e analogia sugerida) e atualiza o status do conceito (`Não iniciado` → `Em revisão` → `Dominado`).
  4. **Mapa Mental & Revisão:** 1 mapa dinâmico por **disciplina inteira**, gerável/atualizável sob demanda, colorido pelo status de domínio Feynman de cada conceito, integrando anotações e exercícios resolvidos para revisão pré-prova.
- **Lembretes / Agenda:** avisos e prazos (ex.: provas, entregas) ficam em uma área separada de **Lembretes** (nunca flutuando/sobrepondo o conteúdo das telas).
- UI em formato de **caderno** limpo e bem alinhado, alvo Samsung Galaxy Tab S6.

## 9. Regras de negócio do produto
- **Autenticação (IAM):** sem login por e-mail e senha. Apenas OIDC/provedores externos prontos (ex.: Keycloak ou solução de auth gerenciada), inicialmente **Google**, **Apple** e **Microsoft Entra ID**. Nome e foto do aluno vêm direto do provedor.
- **Onboarding do aluno:**
  1. Autenticação via OIDC (traz nome e foto).
  2. Seleção do **Bacharelado Interdisciplinar (BI)**: **BC&T** (Ciência e Tecnologia) ou **BC&H** (Ciências e Humanidades), mais o **curso específico** (ex.: Engenharia Aeroespacial, Economia, etc.).
  3. Indicação das **disciplinas já concluídas**: o aluno pode marcar manualmente na lista do catálogo **ou** enviar o **PDF do Histórico Escolar emitido pelo SIGAA**, para que um agente de IA identifique automaticamente as matérias concluídas (e reprovadas/pendentes), marque-as no sistema e **monte a grade dos próximos quadrimestres** com base no PPC e nas ofertas de disciplinas (seed via planilhas).
  4. **Escopo de carregamento inicial:** após a grade montada, o sistema carrega listas, conteúdos e organização de estudo **apenas para o quadrimestre atual ou o próximo imediato à data do onboarding** (não pré-carrega quadrimestres distantes).
- **Estrutura oficial do Histórico Escolar SIGAA (UFABC) — referência para o parser de IA:**
  - *Vínculo:* Curso, Status Discente (`ATIVO`, etc.), Currículo/PPC (ex.: `BCT 2022 - 2023.1`), Modalidade, Campus (`SANTO ANDRÉ`, `SÃO BERNARDO DO CAMPO`), Turno (`M`, `N`), Ano/Período Letivo Inicial, Período Letivo Atual, Forma de Ingresso, Trancamentos (lista de quadrimestres).
  - *Coeficientes exibidos:* `CR`, `CA`, `CP`, `IK` (Afinidade), `CRECE`, `CAECE`, `CPECE`, `IKECE`, `CAIK` (Aproveitamento de Integralização).
  - *Componentes Curriculares Cursados/Cursando:* Ano/Período Letivo, Categoria (`OBR`, `OL`, `LIV`, `ATC`), Código, Nome, Créditos, CH (1 crédito = 12h), CH EXT (extensão), Turma, Conceito (`A`–`F`, `O`, `--`), Situação (`APR`, `APRN`, `CANC`, `DISP`, `MATR`, `REC`, `REP`, `REPF`, `REPMF`, `REPN`, `REPNF`, `TRANC`, `TRANS`, `INCORP`, `CUMP`), Docente(s). Linhas de `ENADE` (0 cr) devem ser ignoradas na grade.
  - *Carga Horária Integralizada/Pendente:* Obrigatórias, Optativos (OL), Livres, Extensionistas (Atividades/Disciplinas/Total), Complementares e Total — com colunas Exigido, Integralizado, Saldo e Pendente (ex.: BC&T 2022-2023.1 exige 1008h OBR [84 cr], 384h Optativos [32 cr], 720h Livres [60 cr], 240h Extensionistas [20 cr], 48h Complementares [4 cr] = 2400h [200 cr]).
  - *Componentes Curriculares Obrigatórios Pendentes:* tabela com Código, Nome, CH e Créditos.
  - *Convalidações:* equivalências de código entre versões de currículo (ex.: `BCS0001-25` cumprido através de `BCS0001-15`) — o parser deve considerar a disciplina equivalente como concluída.
  - *Privacidade (LGPD):* o PDF contém RG, CPF, data de nascimento e matrícula; o parser deve extrair **somente dados acadêmicos** e descartar/não persistir documentos pessoais.
- **Seed (PPC, disciplinas e ofertas):** global, somente leitura (vindo de planilhas). O aluno só instancia seu progresso (status, notas, quadrimestre) sobre o catálogo.
- **Cadastro de matéria:** dois caminhos para plano de ensino — (a) busca automatizada por IA (lê PPC/ementa conforme a universidade), (b) upload do plano do professor (geralmente PDF). Idem para listas de exercícios: automática ou inserida pelo aluno.
- **Conceitos das listas:** listas misturam assuntos (ex.: FVV com cônicas e derivadas). O sistema sugere taxonomia baseada na ementa; o aluno **valida, mescla ou renomeia**. Exercícios agrupados por conceito, em ordem.
- **Vídeos:** indexação aberta do YouTube (aulas públicas, resoluções, canais de professores UFABC, criadores de exatas). Direitos autorais/privacidade de listas: ignorar no MVP.
- Planos/listas mudam a cada período letivo: versionar por período.
- Todo o progresso do curso (CP, créditos por categoria, quad.) é rastreado dentro do Sistema de Formação.

## 10. Decisões resolvidas
- **Metas de créditos (convenção do catálogo/seed = planilha):** 108 cr BC&T (84 obrigatórios + 24 complementares) + 202 cr Eng. Aeroespacial = **310 cr** (PPC vigente de Aeroespacial). Os 108 são a parcela própria do BC&T na matriz integrada; os 202 englobam disciplinas específicas e comuns das engenharias. Os valores ~190 / ~300–320 da §6 são referência genérica e **não** valem para o seed.
- **T-P-E-I:** ver §5 (canônico 4 números; legado 3 números com E=0; CP soma T+P+E).
- **Slots:** limite de layout apenas (§3, §7).
- **Exemplos da §6:** T-P-I listados são ilustrativos; o seed vem do catálogo oficial.

## 11. Lacunas (não definidas)
- Faixas numéricas exatas de teto de créditos por CR/CA (só a faixa tipica de 24–32 cr é conhecida).
- Mínimo de créditos por quadrimestre.
- Regras do edital de opção de curso (datas, vagas, pesos).
- Regra de teto de créditos livres e limitadas por PPC/ano.
- PPCs oficiais completos (BC&T e EAERO) — aguardando envio.
