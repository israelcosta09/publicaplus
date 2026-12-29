# Regras de Arquitetura e Código Frontend (React + Vite + TypeScript) — Publica+

Regras obrigatórias para todo código frontend em `apps/web`:

## 1. Stack e Arquitetura Modular (1 Módulo por Microsserviço) + 3 Camadas + Atomic Design
- **React + Vite + TypeScript** (strict mode), **TanStack Router**, **TanStack React Query**, **Tailwind CSS**, **Yarn**, **Online-first no MVP**.
- Nomes de domínio e código em **português (pt-BR)** alinhados à `docs/arquitetura/linguagem-ubiqua.md`.
- **Estrutura Modular (preparada para futuros Microfrontends):**
  - `src/shell/`: rotas globais (TanStack Router), composição dos módulos e layout principal.
  - `src/shared-kernel/`: HTTP client, auth OIDC, tokens do caderno e átomos compartilhados.
  - `src/modulos/<nome-do-microsservico>/`: **1 módulo desacoplado para cada microsserviço**, cada um contendo suas **3 camadas obrigatórias**:
    1. **`entidades/`**: classes/modelos que representam os objetos vindos do backend, **com comportamentos ricos** que podem inclusive envolver a UI e retornar `TSX` (ex.: `lembrete.renderizarBadge()`, `disciplina.renderizarStatus()`).
    2. **`gateways/`**: responsáveis exclusivamente pelas chamadas HTTP REST à API (via `shared-kernel`) e pela conversão das respostas em **instâncias de `entidades/`**.
    3. **`ui/`**: hooks de **React Query** (`queries/` e `mutations/` que chamam os `gateways/`) e componentes organizados estritamente em **Atomic Design** (`atomos/`, `moleculas/`, `organismos/`, `templates/`, `paginas/`).

## 2. Estética de Caderno e Navegação Global
- Folha pautada (`#FDF8EC`, pautas `#C8DCF0`, margem vermelha `#E57373`, espiral lateral), tipografia `Inter` (corpo/títulos) + `Kalam` (logo `Publica+` e anotações manuscritas).
- **Ícones:** exclusivamente vetoriais SVG (`lucide-react` 24×24px). Proibido usar letras ou emojis como ícones.
- **Header Limpo + Menu Lateral:** `[≡]` (abre Drawer) + Logo `Publica+` + `› Breadcrumb` clicável — sem repetir pílulas de navegação na direita.
- **Workspace Integrado do Caderno:** manter fixos as Abas das Matérias e o Índice de Conceitos enquanto o aluno navega pelas 4 abas (`Anotações & Vídeo`, `Lista Guiada & OCR`, `Validação Feynman`, `Mapa Mental`).

## 3. Canvas (Excalidraw) e Voz (Web Speech API)
- **Excalidraw** otimizado para tablet **Samsung Galaxy Tab S6 + S Pen** (toolbar enxuta: Caneta [botão lateral = borracha], Marca-texto, LaTeX; exportação PNG para OCR).
- **Web Speech API** (`pt-BR`) no navegador para transcrição de áudio no Método Feynman, sempre acompanhada do `Canvas de Apoio` visível.

## 4. Integração REST
- Respeitar o contrato REST do backend: `POST /recurso` sem `id` no body, `PUT /recurso/{id}` com `id` na rota, enviando o JWT já com claims no header `Authorization: Bearer <token>`.
