# Regras de Arquitetura e Código Frontend (React + Vite + TypeScript) — Publica+

Regras obrigatórias para todo código frontend em `web/`:

## 1. Stack e Arquitetura Modular (1 Módulo por Microsserviço) + 3 Camadas + Atomic Design
- **React + Vite + TypeScript** (strict mode), **TanStack Router**, **TanStack React Query**, **Tailwind CSS**, **Yarn**, **Online-first no MVP**.
- **Contrato Único:** seguir exatamente os nomes de campos, enums e query params expostos pelo Backend/OpenAPI (rotas do app em inglês, ex.: `/reminders`, `/reminders/new`).
- **Todo código, pastas, módulos, classes, hooks, rotas internas e tipos devem ser em inglês (`en-US`). Apenas os textos visíveis nas telas para o usuário final permanecem em português (pt-BR).**
- **Estrutura Modular (preparada para futuros Microfrontends):**
  - `src/shell/`: rotas globais (TanStack Router), composição dos módulos e layout principal.
  - `src/shared-kernel/`: HTTP client (`api/httpClient.ts`), auth OIDC, tokens do caderno e átomos compartilhados (`ui/atoms/`).
  - `src/modules/<service-name>/`: **1 módulo desacoplado para cada microsserviço**, cada um contendo suas **3 camadas obrigatórias**:
    1. **`entities/`**: classes/modelos que representam os objetos vindos do backend, **com comportamentos ricos** que podem inclusive envolver a UI e retornar `TSX` (com textos em pt-BR para o usuário).
    2. **`gateways/`**: responsáveis exclusivamente pelas chamadas HTTP REST à API (via `shared-kernel`) e pela conversão das respostas em **instâncias de `entities/`**. **Sem DTOs no frontend** — entradas e saídas cruas da API podem ser tipadas como `any` na borda do gateway antes de instanciar a entidade.
    3. **`ui/`**: hooks de **React Query** (`queries/` e `mutations/` que chamam os `gateways/`) e componentes organizados estritamente em **Atomic Design** (`atoms/`, `molecules/`, `organisms/`, `templates/`, `pages/`).

## 2. Estética de Caderno e Navegação Global
- Folha pautada (`#FDF8EC`, pautas `#C8DCF0`, margem vermelha `#E57373`, espiral lateral), tipografia `Inter` (corpo/títulos) + `Kalam` (logo `Publica+` e anotações manuscritas).
- **Ícones:** exclusivamente vetoriais SVG (`lucide-react` 24×24px). Proibido usar letras ou emojis como ícones.
- **Header Limpo + Menu Lateral:** `[≡]` (abre Drawer) + Logo `Publica+` + `› Breadcrumb` clicável — sem repetir pílulas de navegação na direita.
- **Workspace Integrado do Caderno:** manter fixos as Abas das Matérias e o Índice de Conceitos enquanto o aluno navega pelas 4 abas (`Anotações & Vídeo`, `Lista Guiada & OCR`, `Validação Feynman`, `Mapa Mental`).

## 3. Canvas (Excalidraw) e Voz (Web Speech API)
- **Excalidraw** otimizado para tablet **Samsung Galaxy Tab S6 + S Pen** (toolbar enxuta: Caneta [botão lateral = borracha], Marca-texto, LaTeX; exportação PNG para OCR).
- **Web Speech API** (`pt-BR`) no navegador para transcrição de áudio no Método Feynman, sempre acompanhada do `Canvas de Apoio` visível.

## 4. Integração REST e Testes (Apenas E2E com Playwright)
- Respeitar o contrato REST do backend: `POST /recurso` sem `id` no body, `PUT /recurso/{id}` com `id` na rota.
- **Axios Interceptor obrigatório (`shared-kernel/api/httpClient.ts`):** todos os `gateways/` devem usar o `httpClient` (baseado em **Axios**), que injeta `Authorization: Bearer <token>` automaticamente via request interceptor — **nunca** passar `token` manualmente pelos hooks React Query nem repetir `useAuth()` para ler o token em cada query/mutation.
- **Sem testes de unidade no frontend:** toda validação do frontend é feita exclusivamente via **testes E2E com Playwright** conduzidos pelo agente **QA Engineer** (`.agent/workflows/qa-engineer.md`).
- **Regressão obrigatória após refatoração:** após qualquer refatoração no frontend (ex.: `httpClient`, gateways, queries ou rotas), reexecutar obrigatoriamente `tsc --noEmit`, `vite build` e os testes **Playwright E2E reais** para garantir que nada quebrou.
