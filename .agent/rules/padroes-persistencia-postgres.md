# Persistence Standards: PostgreSQL + DDD — Publica+

Mandatory rules for data modeling, `DbContext`, `IEntityTypeConfiguration<T>`, and DbUp SQL scripts across all `.NET 10` microservices.

## 1. General Naming (`snake_case`)
- All PostgreSQL identifiers (tables, columns, PKs, FKs, indexes, constraints) must be lowercase **`snake_case`**.
- Explicit constraint names:
  - Primary Key: `pk_<table>`
  - Foreign Key: `fk_<table>_<ref_table>_<column>`
  - Index: `ix_<table>_<column>`
  - Unique: `uq_<table>_<column>`
- Native PostgreSQL types: `uuid` for IDs, `timestamptz` for timestamps with timezone, `numeric(p,s)` for exact decimals, and `jsonb` only for non-relational semi-structured data.

## 2. Value Objects (VO) Mapping
- Value Objects **do not** become their own tables (except VO collections without identity requiring an auxiliary table tied to the aggregate).
- **Composite VOs** (e.g., `CreditsTpei`, `Period`): flattened into the owner entity table using double underscore (`__`): `<vo_name>__<attribute>` in `snake_case` (e.g., `credits__theory`, `credits__practice`).
- **Single-Value VOs** (e.g., `Email`, `ReminderType`): mapped as **`<vo_name>__value`** in `snake_case` (e.g., `email__value`, `type__value`). Strongly Typed IDs of the entity (`id`) and cross-aggregate references (`<aggregate>_id`, e.g., `student_id`) remain scalar `uuid` columns.

## 3. One Entity per Table & Aggregate Isolation
- **1 Domain Entity = 1 Table** (no complex polymorphic table inheritance).
- **Cross-Aggregate References:** store only the external aggregate's Strongly Typed ID (`<aggregate>_id`, e.g., `student_id`) as a scalar column — **never** navigation properties between different Aggregate Roots.
- **Internal Aggregate Entities:** mandatory FK (`ON DELETE CASCADE`) to the Aggregate Root and no standalone repositories.

## 4. Infrastructure Isolation (`Syntactic/Persistence/`)
- Never leak database attributes (`[Column]`, `[Table]`) into `Domain/`.
- Keep `DbContext`, `IEntityTypeConfiguration<T>`, and `Migrations/` inside `Syntactic/Persistence/`.
- Use `OwnsOne` / `ComplexProperty` for composite VOs and `HasConversion` for single-value VOs.
- Apply schema changes via each microservice's dedicated **DbUp** project (never auto-migrate on service startup).
- **Row Level Security (RLS):** all student-owned tables must enable PostgreSQL RLS (`ALTER TABLE <table> ENABLE ROW LEVEL SECURITY`) with policies scoped to `student_id = current_setting('app.current_student_id', true)::uuid`.
