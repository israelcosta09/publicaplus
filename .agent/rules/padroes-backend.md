# Regras de Arquitetura e Código Backend (.NET) — Publica+

Regras obrigatórias para todo código backend e documentação técnica do Publica+.

## 1. Identidade e Autenticação
- O serviço/broker de **Identidade** (OIDC: Google, Apple, Microsoft Entra ID) já emite o token final contendo todas as **claims importantes** para os microsserviços (não fazer Token Exchange em cada microsserviço).

## 2. REST, OpenAPI e Input/Output Formatters (Mark Seemann)
- Todos os endpoints devem seguir **REST à risca**.
- Documentação automática com **OpenAPI + Scalar**.
- **Controllers ASP.NET Core (`[ApiController]`):** usar Controllers em vez de Minimal APIs (`RouteGroupBuilder`).
- **Sem DTOs:** não criar DTOs (há apenas uma interface de contato por endpoint). Os objetos de domínio devem ser marcados com **`[AggregateRoot]`**, **`[Entity]`** ou **`[ValueObject]`** (`SharedKernel/Domain/Attributes/`), e entram/saem automaticamente via **`EntityInputFormatter` / `EntityOutputFormatter`** registrados no MVC (`[FromBody] Reminder reminder` já chega construído, validado e com `Id`/`StudentId` preenchidos — **não recriar a entidade no controller**; as validações vivem no construtor e o evento de domínio é disparado por um método de ação dentro da própria entidade, ex.: `reminder.Launch()`):
  - **VOs de valor único no JSON:** serializados e desserializados como **scalar puro** (ex.: `"type": "EXAM"`, `"id": "uuid"`), nunca como `{ "code": "EXAM" }`.
  - **Row Level Security (RLS) por `StudentId`:** todo repositório/endpoint de dados do aluno aplica isolamento por `StudentId` (extraído da claim `sub` do JWT) combinado com **Row Level Security (RLS)** no PostgreSQL (`current_setting('app.current_student_id')`).
  - **Contrato Único:** antes de o Dev Frontend implementar um `gateway`, o contrato exato da entidade/OpenAPI do Backend é a fonte da verdade única.
  - **Estrutura do Monorepo:** `backend/` (`PublicaPlus.sln`, `src/`, `tests/`), `infra/`, `web/`.
  - `POST`: não recebe `id` no payload.
  - `PUT`: recebe o `id` via **route param** (`PUT /recurso/{id}`), nunca no body; o formatter entrega a entidade já construída/validada.
  - Identidade/claims do usuário já chegam formatadas.

## 3. Camadas Obrigatórias e `SharedKernel`
1. **`Domain`**: entidades e agregados (`class`), value objects (`record struct` ou `struct`), **Strongly Typed IDs** (todos os IDs de entidades são objetos, nunca tipos primitivos), serviços de domínio, **eventos emitidos** (`Domain/Events/`), **implementação dos repositórios acessando PostgreSQL diretamente via EF Core ou Npgsql**, factories, errors, builders. **Todo código, projetos, pastas, classes, métodos, endpoints e tabelas devem ser escritos em inglês (`en-US`).**
2. **`Application`**: APIs (endpoints REST), filas/consumidores de eventos (Wolverine), **eventos consumidos** (`Application/Eventos/` — desacoplados do emissor), workers e serviços de aplicação (**apenas** quando houver reuso real entre APIs e lógica orquestrando o `Domain`).
3. **`Semantic`**: abstrações concretas de capacidade externa com **inputs e outputs 100% agnósticos de provedor**, sempre organizadas em **pasta dedicada por capacidade + subpasta `Models/`** (ex.: `Semantic/BlobStorage/BlobStorage.cs` + `Semantic/BlobStorage/Models/ReferenciaArquivo.cs`). Quando já existir SDK oficial (ex.: AWS SDK S3), a `Semantic` pode chamá-la diretamente sem precisar de `Syntactic`.
4. **`Syntactic`**: implementações explícitas de recursos externos (com `Models/` quando necessário para APIs externas) e **persistência EF Core** (`Syntactic/Persistencia/` com `DbContext`, `EntityTypeConfigurations` e `Migrations/`).
5. **Migrations & Seeds (`DbUp`):** os serviços **não** aplicam migrations automaticamente no startup. Cada microsserviço possui seu **banco de dados próprio** e seu **módulo DbUp** (com tabelas e seeds dos seus agregados).
6. **`SharedKernel`**: segue **exatamente a mesma estrutura de pastas de um serviço normal** (`Domain/`, `Application/`, `Semantic/`, `Syntactic/`). Os **Input/Output Formatters padrão** vivem em `SharedKernel/Application/Formatters/`.
7. **Borda & Identidade (`.NET 10` + Aspire):** **API Gateway (YARP)** em `src/Gateway/` e **Identity Broker OIDC (Keycloak)** em container no Aspire (ambiente local idêntico à produção).

## 4. Estratégia de Testes
- **`Domain` (lógica pura — entidades, VOs, factories, serviços de domínio):** **testes unitários**.
- **Repositórios (em `Domain`) e demais camadas (`Application`, `Semantic`, `Syntactic`, tudo que acessa banco/fila/storage/API):** **testes de integração** usando sempre **Testcontainers** para simular o recurso real (PostgreSQL, S3/MinIO, etc.).
- **Regressão obrigatória após refatoração:** após qualquer refatoração no backend, reexecutar obrigatoriamente `dotnet build` e os testes (`dotnet test`) para garantir que nada quebrou.

## 5. Observabilidade e Orquestração (.NET Aspire + Grafana Stack)
- **.NET Aspire** (`AppHost` + `ServiceDefaults`) e **OpenTelemetry** (logs, traces e métricas) desde o início.
- Infraestrutura de observabilidade com **Grafana Alloy** + **Loki** (logs) + **Mimir** (métricas) + **Tempo** (traces) + **Grafana** com dashboard inicial provisionado e **Exemplars** habilitados (cada métrica com amostragem de requests ligada ao `trace_id` no Tempo).

## 6. Restrições Rígidas de Design Orientado a Objetos
- **CQS nos Repositórios (Command-Query Separation):** queries (`Get*`, `List*`) retornam dados sem efeitos colaterais; commands (`AddAsync`, `UpdateAsync`, `DeleteAsync`) **nunca** retornam `Task<bool>` — devem retornar **`Task`** ou **`Task<Result>`** (`SharedKernel/Domain/Results/Result.cs`).
- **Não utilizar `interface`:** sempre que considerar criar uma interface, **perguntar ao usuário antes**.
- **Não utilizar métodos `private`:** sempre que considerar criar um método privado, **pedir permissão ao usuário antes** — o padrão é segregar responsabilidades em outras classes. *(Exceção aprovada: construtor `private` sem parâmetros é liberado **exclusivamente** para o EF Core nas entidades/agregados.)*
- **IDs de entidades:** sempre objetos tipados (Strongly Typed IDs), nunca `Guid`/`int`/`string` crus.
- **Value Objects:** sempre `record struct` ou `struct`.
- **Entidades / Agregados:** sempre `class`.

## 7. Padronização de Erros HTTP (RFC 9457 — Problem Details for HTTP APIs)
- Todas as respostas de erro HTTP (`4xx` e `5xx`) de todos os microsserviços e do `Gateway` devem seguir estritamente a **RFC 9457** (sucessora da RFC 7807 — *Problem Details for HTTP APIs*) com `Content-Type: application/problem+json`.
- **Campos obrigatórios no retorno:**
  - `type`: URI estável identificando a categoria do erro (ex.: `https://publicaplus.dev/problems/validation-error`, `not-found`, `unauthorized`, `conflict`, `internal-server-error`).
  - `title`: resumo curto e estável do tipo de erro.
  - `status`: código de status HTTP numérico (`400`, `401`, `403`, `404`, `409`, `500`).
  - `detail`: explicação específica da ocorrência (nunca expor stack trace ou detalhes internos em `500` fora de `Development`).
  - `instance`: caminho da requisição (`HttpContext.Request.Path`).
  - Extensões padronizadas: `traceId` (correlacionado ao OpenTelemetry/Tempo) e `errors` (para falhas de validação `400`).
- **Middleware obrigatório:** todo microsserviço e o `Gateway` devem registrar `builder.Services.AddPublicaPlusProblemDetails()` e `app.UsePublicaPlusProblemDetails()` (`SharedKernel/Application/Http/`), garantindo que exceções não tratadas (`ArgumentException` → `400`, `UnauthorizedAccessException` → `401`, `KeyNotFoundException` → `404`, `InvalidOperationException` → `409`, demais → `500`) e status codes de erro sejam sempre formatados como `application/problem+json`.
