# Regras de Arquitetura e Código Backend (.NET) — Publica+

Regras obrigatórias para todo código backend e documentação técnica do Publica+.

## 1. Identidade e Autenticação
- O serviço/broker de **Identidade** (OIDC: Google, Apple, Microsoft Entra ID) já emite o token final contendo todas as **claims importantes** para os microsserviços (não fazer Token Exchange em cada microsserviço).

## 2. REST, OpenAPI e Input/Output Formatters (Mark Seemann)
- Todos os endpoints devem seguir **REST à risca**.
- Documentação automática com **OpenAPI + Scalar**.
- **Sem DTOs:** não criar DTOs (há apenas uma interface de contato por endpoint). Os objetos de domínio devem ser marcados com **`[AggregateRoot]`**, **`[Entity]`** ou **`[ValueObject]`** (`SharedKernel/Domain/Attributes/`), e entram/saem automaticamente via **`EntityInputFormatter` + `.WithDomainInput<T>()`** (sem código repetido de leitura/validação/atribuição de `Id` nos endpoints):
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

## 5. Observabilidade e Orquestração (.NET Aspire + Grafana Stack)
- **.NET Aspire** (`AppHost` + `ServiceDefaults`) e **OpenTelemetry** (logs, traces e métricas) desde o início.
- Infraestrutura de observabilidade com **Grafana Alloy** + **Loki** (logs) + **Mimir** (métricas) + **Tempo** (traces) + **Grafana** com dashboard inicial provisionado e **Exemplars** habilitados (cada métrica com amostragem de requests ligada ao `trace_id` no Tempo).

## 6. Restrições Rígidas de Design Orientado a Objetos
- **Não utilizar `interface`:** sempre que considerar criar uma interface, **perguntar ao usuário antes**.
- **Não utilizar métodos `private`:** sempre que considerar criar um método privado, **pedir permissão ao usuário antes** — o padrão é segregar responsabilidades em outras classes. *(Exceção aprovada: construtor `private` sem parâmetros é liberado **exclusivamente** para o EF Core nas entidades/agregados.)*
- **IDs de entidades:** sempre objetos tipados (Strongly Typed IDs), nunca `Guid`/`int`/`string` crus.
- **Value Objects:** sempre `record struct` ou `struct`.
- **Entidades / Agregados:** sempre `class`.
