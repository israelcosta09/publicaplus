---
name: conventional-commits
description: Mandatory standard for Git commits and branch names in Publica+. Always use this skill when creating commits or branches: English (en-US) messages following Conventional Commits with scopes aligned to the DDD Bounded Contexts.
---

# Skill: Conventional Commits & Branches (en-US) — Publica+

Use this skill **every time** you create a commit or branch in the Publica+ repository.

## 1. Commit Message Format

```text
<type>(<optional-scope>): <short imperative description in English>

[optional body — explains "why", not "how"]

[optional footer — e.g., BREAKING CHANGE: ... or Closes #123]
```

## 2. Allowed Types

| Type | When to use |
|---|---|
| `feat` | New domain or user-facing feature |
| `fix` | Bug fix |
| `docs` | Documentation, Mermaid diagrams, ADRs, agents, ubiquitous language |
| `refactor` | Code refactoring without changing behavior |
| `style` | Formatting, linting, whitespace |
| `test` | Adding or updating automated tests |
| `chore` | Build, dependencies, config, seed scripts, tooling |
| `perf` | Performance improvement |
| `ci` | CI/CD pipelines |
| `build` | Build system or packaging changes |

## 3. Recommended Scopes
`identity`, `onboarding`, `catalog`, `planning`, `curation`, `notebook`, `feynman`, `videos`, `mindmap`, `reminders`, `documents`, `ai`, `shared-kernel`, `gateway`, `infra`, `frontend`, `backend`, `agents`, `architecture`, `design`.

## 4. Writing Rules
1. **Language:** strictly **English (`en-US`)** for both commits and branch names.
2. **Imperative mood:** `add`, `fix`, `remove`, `update`, `refactor` (never `added`, `fixed`).
3. **Lowercase** after the colon and **no trailing period** in the subject.
4. **Max length:** 72 characters for the subject line.
5. **Breaking changes:** add `!` after type/scope (e.g., `feat(planning)!: switch credits schema to T-P-E-I`) and detail in `BREAKING CHANGE:`.
6. **Atomic commits:** separate unrelated changes into distinct commits.

## 5. Branch Naming (Conventional Commits in English)
```text
<type>/<scope>-<short-kebab-description>
```
Examples:
- `feat/reminders-crud-endpoints`
- `feat/notebook-excalidraw-toolbar`
- `fix/planning-chain-reallocation`
- `refactor/persistence-postgres-ddd`
- `docs/architecture-c4-diagrams`
- `chore/infra-grafana-alloy-stack`

## 6. Valid Commit Examples
- `feat(reminders): add reminder creation and update endpoints`
- `refactor(persistence): apply snake_case and flattened value objects`
- `chore(infra): configure grafana alloy with loki mimir and tempo`
- `docs(architecture): add postgres ddd persistence specification`
