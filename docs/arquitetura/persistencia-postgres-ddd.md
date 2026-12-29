# Persistence Specification: PostgreSQL + DDD — Publica+

Official persistence standard fixed by the Software Architect (`.agent/rules/padroes-persistencia-postgres.md`).

## 1. Fixed Project-Wide Rules
1. **Naming (`snake_case`):** all tables, columns, PKs, FKs, indexes, and constraints use lowercase `snake_case`.
   - `pk_<table>` · `fk_<table>_<ref_table>_<column>` · `ix_<table>_<column>` · `uq_<table>_<column>`
2. **PostgreSQL Native Types:** `uuid` for IDs, `timestamptz` for timestamps, `numeric(p,s)` for exact decimals (CR/CA/CP), `jsonb` only for semi-structured payloads (e.g., Excalidraw scene elements).
3. **Value Objects (VO):**
   - **Composite VOs:** flattened into the owner table as `<vo_name>__<attribute>` (e.g., `credits__theory`, `credits__practice`, `credits__extension`, `credits__individual`).
   - **Single-Value VOs:** mapped as **`<vo_name>__value`** (e.g., `type__value`, `email__value`, `grade__value`).
   - **Entity IDs & Cross-Aggregate IDs:** `id` (`uuid`, PK) and `<aggregate>_id` (`uuid`, scalar column — never navigation properties across Aggregate Roots).
4. **One Entity = One Table:** internal aggregate entities hold a mandatory FK (`ON DELETE CASCADE`) to the Aggregate Root and have no standalone repository.
5. **Infrastructure Isolation:** `DbContext` and `IEntityTypeConfiguration<T>` live in `Syntactic/Persistence/`. No `[Table]` or `[Column]` attributes in `Domain/`. `private` parameterless constructors are allowed **exclusively** for EF Core.
6. **Migrations Ownership:** each microservice's dedicated **DbUp** project owns all SQL migration and seed scripts.

## 2. Domain → PostgreSQL Mapping ("De → Para")

| Aggregate / Entity (`Domain`) | Table (`PostgreSQL`) | Property / VO (`C#`) | Column (`snake_case`) | Type | Constraints / Notes |
|---|---|---|---|---|---|
| `Reminder` (AR) | `reminders` | `Id` (`ReminderId`) | `id` | `uuid` | `pk_reminders` |
| `Reminder` (AR) | `reminders` | `StudentId` (`StudentId`) | `student_id` | `uuid` | `NOT NULL`, `ix_reminders_student_id` (cross-AR scalar ID) |
| `Reminder` (AR) | `reminders` | `Type` (`ReminderType` — Single VO) | `type__value` | `varchar(50)` | `NOT NULL` (`HasConversion`) |
| `Reminder` (AR) | `reminders` | `ScheduledFor` | `scheduled_for` | `timestamptz` | `NOT NULL`, `ix_reminders_scheduled_for` |
| `CatalogCourse` (AR) | `catalog_courses` | `Credits` (`CreditsTpei` — Composite VO) | `credits__theory`, `credits__practice`, `credits__extension`, `credits__individual` | `smallint` | `OwnsOne` / `ComplexProperty` |
| `DegreePlan` (AR) | `degree_plans` | `AcademicCoefficients` (Composite VO) | `coefficients__cr`, `coefficients__ca`, `coefficients__cp` | `numeric(5,4)` | Flattened on `degree_plans` |
| `FeynmanAttempt` (AR) | `feynman_attempts` | `ConceptId` (Cross-AR ID) | `concept_id` | `uuid` | Scalar ID only (no navigation) |
| `FeynmanAttempt` (AR) | `feynman_attempts` | `Feedback` (Composite VO) | `feedback__mastered_points`, `feedback__gaps`, `feedback__analogy` | `jsonb` / `text` | Flattened on `feynman_attempts` |

## 3. Acceptance Criteria for Dev Backend
- Zero EF Core / database attributes (`[Table]`, `[Column]`) inside `Domain/`.
- All `IEntityTypeConfiguration<T>` explicitly declare `ToTable`, `HasKey` + `HasName("pk_...")`, `HasIndex` + `HasDatabaseName("ix_...")`, `HasConversion` for single-value VOs (`<vo>__value`), and `ComplexProperty`/`OwnsOne` for composite VOs (`<vo>__<prop>`).
- DbUp SQL scripts match the EF Core model 1:1 (same table/column/constraint names and native PostgreSQL types).
- `dotnet build` and unit/integration tests pass with zero errors.
