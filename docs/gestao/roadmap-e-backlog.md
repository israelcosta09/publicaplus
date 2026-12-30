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
| **4** | **Onboarding (SIGAA via IA ou Manual) + Home** | `DegreePlanning.Service` + `AiOrchestration.Service` + `DocumentManagement.Service` + `02`, `03`, `03b` | Pendente |
| **5** | **Sistema de Formação (Matriz, CR/CA/CP, Realocação em Cadeia e Histórico)** | `DegreePlanning.Service` + `05`, `05b`, `11` | Pendente |
| **6** | **Nova Matéria & Curadoria de Conceitos (IA / PDF)** | `CourseCuration.Service` + `AiOrchestration.Service` + `03c` | Pendente |
| **7** | **Workspace do Caderno (Excalidraw + LaTeX + Videoaula no minuto)** | `StudyNotebook.Service` + `VideoIndexing.Service` + `06`, `06b` | Pendente |
| **8** | **Lista Guiada & Correção Diagnóstica OCR (Multimodal)** | `StudyNotebook.Service` + `AiOrchestration.Service` + `07a`, `07` | Pendente |
| **9** | **Validação Ativa (Método Feynman)** | `ActiveValidation.Service` + `AiOrchestration.Service` + `08a`, `08b`, `08`, `10` | Pendente |
| **10** | **Mapa Mental Dinâmico & Modo Revisão de Prova** | `ReviewReminders.Service` (Consolidação) + `09`, `09b` | Pendente |

---

## 2. Backlog Técnico

| Prioridade | Área | Item | Detalhes |
|---|---|---|---|
| **Alta** | **Monitoramento / Observabilidade** | **Health Checks de serviços externos** | Implementar health checks (`/health` e `/alive`) verificando dependências externas reais de cada microsserviço (**PostgreSQL**, **Keycloak OIDC**, **S3 / BlobStorage**, **Google Gemini** e **YouTube API**), integrados ao `.NET Aspire`, OpenTelemetry e painel de disponibilidade no **Grafana**. |
| **Alta** | **Identidade (Produção)** | **Implementação e validação dos provedores Google, Apple e Microsoft (Entra ID)** | Configurar os 3 Identity Providers federados (`google`, `apple`, `microsoft`) no Keycloak com credenciais reais (`Client ID` / `Client Secret`) e validar o fluxo OIDC ponta a ponta (login, claims `sub`/`name`/`email`/`picture` e logout) em cada um dos 3 provedores. |
| Média | Frontend | Remover DTOs do frontend (`any` na borda dos gateways) | Remover interfaces `*DTO` existentes (`ReminderDTO`, `CatalogCourseDTO`, etc.) nos módulos de `web/src/modules/`, usando `any` para entrada/saída crua da API nos `gateways/` e mantendo apenas as classes de `entities/`. |
| Média | Frontend | Code-splitting de chunks Vite | Aplicar `manualChunks` / lazy loading para `@excalidraw/excalidraw` mantendo o bundle inicial enxuto. |
| Baixa | Segurança / Pacotes | Atualizar versões de pacotes com avisos `NU1902`/`NU1903`/`NU1904` | Revisar atualizações de `Aspire`, `Microsoft.OpenApi` e `OpenTelemetry` no `.NET 10`. |
