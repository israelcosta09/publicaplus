# Publica+

Aplicação web/tablet (foco inicial em **Samsung Galaxy Tab S6 + S Pen**) para estudantes da **UFABC (BC&T + Engenharia Aeroespacial)**, unindo estética de folha de caderno, sistema de formação curricular, estudo guiado por listas com OCR matemático e validação ativa pelo Método Feynman.

---

## Estrutura do Monorepo

```text
publicaplus/
├── backend/                     # Solução .NET 10 (PublicaPlus.sln)
│   ├── src/
│   │   ├── AppHost/             # Orquestração .NET Aspire (Postgres, Keycloak, Gateway, serviços)
│   │   ├── ServiceDefaults/     # OpenTelemetry (Logs, Traces, Métricas + Exemplars)
│   │   ├── SharedKernel/        # Atributos DDD, Formatters sem DTO, RLS Interceptor, Result, JWT
│   │   ├── Gateway/             # YARP Reverse Proxy + OpenAPI/Scalar
│   │   └── services/            # Microsserviços .NET + projetos DbUp dedicados
│   └── tests/                   # Testes unitários (Domain) e integração (Testcontainers)
├── web/                         # Frontend React + Vite + TypeScript + Tailwind + Excalidraw
│   ├── src/
│   │   ├── shared-kernel/       # Axios HTTP Client (Bearer interceptor), Auth OIDC, tokens caderno
│   │   ├── shell/               # TanStack Router, Header Limpo, SideMenuDrawer
│   │   └── modules/             # 1 módulo por microsserviço (entities / gateways / ui Atomic Design)
│   └── e2e/                     # Testes E2E 100% reais com Playwright (sem mocks)
├── infra/
│   ├── identity/keycloak/       # Realm OIDC local (publicaplus)
│   └── observability/           # Grafana Alloy, Loki, Mimir (Exemplars), Tempo e Grafana
└── docs/                        # Arquitetura (DDD, C4, Linguagem Ubíqua), Design e Gestão
```

---

## Pré-requisitos

- **.NET SDK 10.0+** (`dotnet --version`)
- **Node.js 22+** e **Yarn** (`yarn -v` ou `yarn.cmd -v` no Windows)
- **Docker Desktop** em execução (para PostgreSQL, Keycloak, Testcontainers e Grafana Stack)

---

## Como Rodar o Projeto

### 1. Subir o Backend + Infra via .NET Aspire (Recomendado)
```bash
dotnet run --project backend/src/AppHost
```
O Aspire sobe automaticamente PostgreSQL, Keycloak (`realm-publicaplus.json`), Gateway YARP e os microsserviços `.NET 10`, exibindo o dashboard do Aspire com todas as URLs.

### 2. Aplicar Migrations e Seeds (DbUp)
Os serviços **não** aplicam migrations automaticamente no startup. Execute o módulo DbUp de cada microsserviço apontando para o PostgreSQL:
```bash
dotnet run --project backend/src/services/ReviewReminders.DbUp -- "Host=localhost;Port=5432;Database=review_reminders;Username=postgres;Password=postgres"
```

### 3. Subir o Keycloak (Identity Broker OIDC) via Docker Compose
Se quiser rodar o Keycloak isolado (sem o Aspire), use o compose dedicado que já importa automaticamente o realm `publicaplus` (`infra/identity/keycloak/realm-publicaplus.json`):
```bash
docker compose -f infra/identity/docker-compose.identity.yml up -d
```
- **Console Admin:** `http://localhost:8080` (`admin` / `admin`)
- **Discovery OIDC:** `http://localhost:8080/realms/publicaplus/.well-known/openid-configuration`
- **Usuários de teste já importados:** `student.a@ufabc.edu.br` e `student.b@ufabc.edu.br` (senha `PublicaPlus123!`)

### 4. Subir a Stack de Observabilidade (Grafana + Alloy + Loki + Mimir + Tempo)
```bash
docker compose -f infra/observability/docker-compose.observability.yml up -d
```
- **Grafana:** `http://localhost:3000` (dashboard `Publica+ Overview` pré-provisionado com Exemplars ligados ao Tempo)
- **Keycloak Admin:** `http://localhost:8080` (`admin` / `admin`, realm `publicaplus`)
- **Scalar OpenAPI:** `/scalar` no Gateway ou em cada microsserviço

### 4. Rodar o Frontend (`web/`)
```bash
cd web
yarn install
yarn dev
```
Acesse em `http://localhost:5173`.
Variáveis opcionais em `web/.env.local`:
```env
VITE_API_BASE_URL=http://localhost:5101/api/v1
VITE_OIDC_AUTHORITY=http://localhost:8080/realms/publicaplus
VITE_OIDC_CLIENT_ID=publicaplus-web
```

---

## Como Rodar os Testes

### Backend (Unitários + Integração com Testcontainers)
```bash
# Apenas testes unitários (Domain)
dotnet test backend/PublicaPlus.sln --filter "FullyQualifiedName~Unit"

# Todos os testes (incluindo Integração com Testcontainers PostgreSQL — requer Docker)
dotnet test backend/PublicaPlus.sln
```

### Frontend E2E (Playwright — 100% real, sem mocks)
Com o PostgreSQL + DbUp + Keycloak + API rodando:
```bash
cd web
yarn test:e2e:headed    # Executa abrindo o navegador para acompanhamento ao vivo
yarn test:e2e:ui        # Modo interativo do Playwright
```
Relatório HTML gerado em `web/playwright-report/index.html`.
