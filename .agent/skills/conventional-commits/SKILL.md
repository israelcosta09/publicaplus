---
name: conventional-commits
description: Padrão obrigatório para criação de commits Git no projeto Publica+. Use esta skill sempre que for preparar ou executar um commit: mensagens em português (pt-BR) seguindo Conventional Commits, com escopos alinhados aos Bounded Contexts do DDD.
---

# Skill: Conventional Commits (pt-BR) — Publica+

Use esta skill **toda vez** que for criar um commit no repositório do Publica+.

## 1. Formato obrigatório

```text
<tipo>(<escopo opcional>): <descrição curta no imperativo em pt-BR>

[corpo opcional — explica o "porquê" da mudança, não o "como"]

[rodapé opcional — ex.: BREAKING CHANGE: ... ou Closes #123]
```

## 2. Tipos permitidos

| Tipo | Quando usar |
|---|---|
| `feat` | Nova funcionalidade visível ou de domínio |
| `fix` | Correção de bug |
| `docs` | Documentação, diagramas Mermaid, ADRs, agentes, linguagem ubíqua |
| `refactor` | Refatoração de código sem alterar comportamento |
| `style` | Formatação, lint, espaçamento (sem mudança de lógica) |
| `test` | Adição ou ajuste de testes automatizados |
| `chore` | Tarefas de build, dependências, configs, scripts de seed |
| `perf` | Melhoria de desempenho |
| `ci` | Pipelines de CI/CD |
| `build` | Alterações no sistema de build ou empacotamento |

## 3. Escopos recomendados (Bounded Contexts do Publica+)
Use quando a mudança for focada em um contexto específico:
`identidade`, `onboarding`, `catalogo`, `formacao`, `desempenho`, `disciplina`, `listas`, `caderno`, `feynman`, `videoaulas`, `mapa-mental`, `lembretes`, `design`, `arquitetura`, `agentes`.

## 4. Regras de escrita (pt-BR)
1. **Idioma:** sempre em **português do Brasil (pt-BR)**, mantendo termos técnicos/siglas oficiais (OIDC, SIGAA, TPEI, OCR, LaTeX, DDD).
2. **Modo imperativo:** use verbos no imperativo na descrição (`adicionar`, `corrigir`, `remover`, `atualizar`, `recriar`), nunca no passado (`adicionado`, `corrigiu`).
3. **Letra minúscula** após os dois pontos e **sem ponto final** no título.
4. **Limite:** título com no máximo **72 caracteres**.
5. **Breaking changes:** adicione `!` após o tipo/escopo (ex.: `feat(formacao)!: alterar schema de créditos para T-P-E-I`) e detalhe no rodapé `BREAKING CHANGE:`.
6. **Commits atômicos:** se houver mudanças de naturezas diferentes (ex.: docs de arquitetura + código de uma feature), separe em commits distintos.

## 5. Fluxo antes de commitar
1. Rode `git status` e `git diff --staged` (ou `git diff`) para revisar o que entra no commit.
2. Classifique o `<tipo>` e o `<escopo>`.
3. Escreva a mensagem seguindo este padrão e execute `git commit -m "..."`.

## 7. Branches (Conventional Commits)
Os nomes de branches também devem seguir Conventional Commits em pt-BR (kebab-case, sem acentos):
```text
<tipo>/<escopo-opcional>-<descricao-curta>
```
Exemplos:
- `feat/feynman-avaliacao-ativa`
- `fix/formacao-realocacao-cadeia`
- `docs/arquitetura-c4`
- `chore/catalogo-seed-ufabc`
- `refactor/caderno-formatter-entrada`

## 6. Exemplos válidos
- `docs(arquitetura): recriar context map e adicionar linguagem ubíqua`
- `feat(feynman): adicionar avaliação ativa com áudio e canvas de apoio`
- `fix(formacao): corrigir realocação em cadeia após reprovação por falta`
- `chore(catalogo): adicionar seed inicial do PPC de Engenharia Aeroespacial`
- `docs(design): atualizar diagramas de sequência da UI definitiva`
