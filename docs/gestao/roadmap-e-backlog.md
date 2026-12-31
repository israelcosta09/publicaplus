# Roadmap de Fatias Verticais (MVP) e Backlog Técnico — Publica+

Mantido pelo **Project Manager** (`.agent/workflows/project-manager.md`).

## Pipeline Oficial de Entrega
`PM → Atividade → Arquiteto (contrato) → Dev Frontend + Dev Backend (paralelo) → Tarefa pronta → Arquiteto (validação técnica) → QA (casos E2E) → Especialista de Domínio + PM (validação de coerência) → QA (execução Playwright E2E 100% real, sem mocks) → PM → Próxima fatia`

---

## 1. Fatias Verticais do MVP

| # | Fatia Vertical | Microsserviço(s) & Telas Penpot | Status |
|---|---|---|---|
| **1** | **Mural de Lembretes (CRUD + Edição + RLS + E2E real)** | `ReviewReminders.Service` + `ReviewReminders.DbUp` + `04`, `04b` | Concluída (`8/8` E2E reais) |
| **2** | **Identidade OIDC & Shell Autenticado** | Keycloak (`infra/identity/keycloak/`) + `Gateway` JWT + `01. Login OIDC` + `12. Configurações` + `SideMenuDrawer` | Concluída (`5/5` E2E reais) |
| **3** | **Catálogo Curricular UFABC (Seed)** | `CurriculumCatalog.Service` + `CurriculumCatalog.DbUp` (BC&T + Eng. Aeroespacial + Ofertas) | Concluída (`5/5` E2E reais) |
| **4** | **Onboarding (SIGAA via IA ou Manual) + Home** | `DegreePlanning.Service` + `DegreePlanning.DbUp` + `02`, `03`, `03b` | Concluída (`5/5` E2E reais) |
| **5** | **Sistema de Formação (Matriz, CR/CA/CP, Realocação em Cadeia e Histórico)** | `DegreePlanning.Service` + `05`, `05b`, `11` | Concluída (`4/4` E2E reais) |
| **6** | **Nova Matéria & Curadoria de Conceitos (IA / PDF)** | `CourseCuration.Service` + `CourseCuration.DbUp` + `03c` | Concluída (`2/2` E2E reais) |
| **7** | **Workspace do Caderno (Excalidraw + LaTeX + Videoaula no minuto)** | `StudyNotebook.Service` + `VideoIndexing.Service` + `06`, `06b` | Concluída (`4/4` E2E reais) |
| **8** | **Lista Guiada & Correção Diagnóstica OCR (Multimodal)** | `StudyNotebook.Service` + `StudyNotebook.DbUp` + `07a`, `07` | Concluída (`2/2` E2E reais) |
| **9** | **Validação Ativa (Método Feynman)** | `ActiveValidation.Service` + `ActiveValidation.DbUp` + `08a`, `08b`, `08`, `10` | Concluída (`2/2` E2E reais) |
| **10** | **Mapa Mental Dinâmico & Modo Revisão de Prova** | `ReviewReminders.Service` + `ReviewReminders.DbUp` + `09`, `09b` | Concluída (`3/3` E2E reais) |
| **11** | **Folha Limpa (Modo Foco Tablet) & Vídeo Adaptativo** | `StudyNotebook` (`NotebookPage`, `NotebookCanvas` — gaveta retrátil, quadro expandido, layout de vídeo alternável) | Concluída |
| **12** | **Estudo Gradativo com Tutor Socrático por Voz (IA)** | `AiOrchestration.Service` (`/api/v1/ai/socratic-tutor/turn`) + `StudyNotebook` (`SocraticVoiceTutorPanel` — STT/TTS + fórmula/exercício no quadro) | Concluída |

---

## 2. Backlog Técnico

| Prioridade | Área | Item | Detalhes |
|---|---|---|---|
| **Alta** | **Monitoramento / Observabilidade** | **Health Checks de serviços externos** | Implementar health checks (`/health` e `/alive`) verificando dependências externas reais de cada microsserviço (**PostgreSQL**, **Keycloak OIDC**, **S3 / BlobStorage**, **Google Gemini** e **YouTube API**), integrados ao `.NET Aspire`, OpenTelemetry e painel de disponibilidade no **Grafana**. |
| **Alta** | **Monitoramento / Mensageria** | **Observabilidade de processos assíncronos (Wolverine + SSE)** | Instrumentar métricas e traces OpenTelemetry para filas PostgreSQL do Wolverine (`wolverine_queues`, latência de processamento, taxa de sucesso/falha, tamanho da `wolverine_dead_letters`, reprocessamento de dead-letters e conexões SSE ativas) com alertas e painel dedicado no **Grafana**. |
| **Alta** | **FinOps / IA (Grafana)** | **Dashboard FinOps de custos de IA por uso** | Coletar `usageMetadata` (`promptTokenCount`, `candidatesTokenCount`, `totalTokenCount`) de cada chamada ao Google Gemini no `AiOrchestration.Service` via métricas OpenTelemetry (`Meter` / Prometheus/Mimir) categorizadas por operação (`concepts`, `exercises`, `videos`, `feynman`, `ocr`), modelo e estudante, expondo um dashboard **FinOps IA no Grafana** com custo estimado (USD/BRL), consumo de tokens por disciplina/funcionalidade e projeção mensal. |
| **Média** | **Infra / DevEx** | **Container de ferramenta visual de SGBD (pgAdmin / Adminer)** | Adicionar container de administração PostgreSQL (ex.: `pgAdmin` ou `Adminer`) no `AppHost` do `.NET Aspire` pré-configurado para inspecionar rapidamente todos os bancos dos microsserviços (`degree-planning-db`, `study-notebook-db`, `wolverine-messaging-db`, etc.) em ambiente local. |
| **Média** | **Frontend / UX** | **Popover interativo de etapas de preparação nos cards da Home** | Substituir o tooltip `pointer-events-none` / `group-hover` (que fecha ao mover o mouse para rolar a lista de etapas) por um popover clicável/fixável com `pointer-events-auto` (ou ponte de hover), permitindo rolar e acompanhar todas as etapas da IA confortavelmente inclusive em tablet/touch. |
| **Média** | **Design / UX (Caderno)** | **Melhorar dinâmica de anotar e assistir videoaula (layout adaptativo)** | Estudo com Designer para resolver o conflito de proporção entre o quadro Excalidraw e o player de videoaula (atualmente fixo em `320px`, ficando pequeno demais ou tomando espaço demais): avaliar split-pane redimensionável (divisor arrastável), modo Picture-in-Picture (flutuante arrastável sobre a folha) e alternância de layout (lado a lado vs. vídeo no topo em 16:9) otimizado para desktop e tablet (Galaxy Tab S6 + S Pen). |
| **Baixa** | **Mobile / Hardware (S Pen)** | **Suporte nativo ao botão lateral da S Pen (borracha ao segurar)** | No Chrome Android (One UI / Galaxy Tab S6), o sistema intercepta o toque com o botão lateral da S Pen segurado antes de entregar `pointerdown` completo para o Excalidraw. Avaliar wrapper Android (TWA/Capacitor + Samsung S Pen SDK) ou alternativa nativa caso o projeto evolua para app instalável. |
| **Alta** | **Identidade (Produção)** | **Implementação e validação dos provedores Google, Apple e Microsoft (Entra ID)** | Configurar os 3 Identity Providers federados (`google`, `apple`, `microsoft`) no Keycloak com credenciais reais (`Client ID` / `Client Secret`) e validar o fluxo OIDC ponta a ponta (login, claims `sub`/`name`/`email`/`picture` e logout) em cada um dos 3 provedores. |
| **Em andamento** | **Qualidade / Testes (Backend)** | **Aumentar cobertura de testes do backend para até 95% com testes de integração** | Expandida a suíte para **328+ testes** (`AiOrchestration`: 46, `DocumentManagement`: 36, `VideoIndexing`: 42, `ActiveValidation`: 46, `StudyNotebook`: 55, `DegreePlanning`: 35, `CourseCuration`: 28, `ReviewReminders`: 27, `CurriculumCatalog`: 13) cobrindo controllers, repositórios, clients HTTP e domínio. |
| **Concluído** | **Plataforma / IA** | **Microsserviço `AiOrchestration.Service` (Google Gemini Multimodal)** | Implementado com `GeminiClient` (`gemini-2.5-flash` multimodal) + fallback `pt-BR`, integrado a `ActiveValidation.Service` e `StudyNotebook.Service` (`13/13` unit tests). |
| **Concluído** | **Plataforma / Documentos** | **Microsserviço `DocumentManagement.Service` + `DocumentManagement.DbUp` (BlobStorage / LGPD)** | Implementado com `StoredDocument`, `BlobStorage`, PostgreSQL RLS (`publicaplus_app`) e descarte LGPD (`24/24` unit tests). |
| **Concluído** | **Plataforma / Videoaulas** | **Microsserviço `VideoIndexing.Service` + `VideoIndexing.DbUp`** | Implementado com `IndexedVideo` por disciplina, conceito e `timestampSeconds` + PostgreSQL RLS (`36/36` unit tests). |
| Média | Frontend | Remover DTOs do frontend (`any` na borda dos gateways) | Remover interfaces `*DTO` existentes (`ReminderDTO`, `CatalogCourseDTO`, etc.) nos módulos de `web/src/modules/`, usando `any` para entrada/saída crua da API nos `gateways/` e mantendo apenas as classes de `entities/`. |
| Média | Frontend | Code-splitting de chunks Vite | Aplicar `manualChunks` / lazy loading para `@excalidraw/excalidraw` mantendo o bundle inicial enxuto. |
| Baixa | Segurança / Pacotes | Atualizar versões de pacotes com avisos `NU1902`/`NU1903`/`NU1904` | Revisar atualizações de `Aspire`, `Microsoft.OpenApi` e `OpenTelemetry` no `.NET 10`. |
