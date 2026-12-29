# Padrões de Código Frontend (React + Vite + TypeScript) — Publica+

Exemplos de referência obrigatórios para `apps/web`, alinhados às 22 telas definitivas do Penpot, à `docs/arquitetura/linguagem-ubiqua.md` e a `.agent/rules/padroes-frontend.md`.

---

## 1. Estrutura de Pastas (`apps/web/src/`)

```text
apps/web/src/
├── entidades/                          # Camada 1: Modelos do backend + comportamentos (podem retornar TSX)
│   ├── Lembrete.tsx
│   ├── Disciplina.tsx
│   └── TentativaFeynman.tsx
├── gateways/                           # Camada 2: Chamadas HTTP REST retornando instâncias de entidades/
│   ├── clienteHttp.ts
│   ├── lembreteGateway.ts
│   └── formacaoGateway.ts
└── ui/                                 # Camada 3: React Query + Componentes em Atomic Design
    ├── queries/
    │   └── useLembretes.ts             # useQuery / useMutation chamando gateways/
    ├── atomos/                         # Botao, Badge, Input, Icone
    ├── moleculas/                      # CardLembrete, CampoDropdown, ToolbarStylus
    ├── organismos/                     # CabecalhoGlobal, MenuLateralDrawer, CanvasCaderno
    ├── templates/                      # TemplateFolhaCaderno, TemplateWorkspaceCaderno
    └── paginas/                        # PaginaHome, PaginaMuralLembretes, PaginaCaderno...
```

---

## 2. Tokens do Caderno (`compartilhado/estilos/tokens-caderno.css`)

```css
:root {
  --papel-creme: #FDF8EC;
  --pauta-azul: #C8DCF0;
  --margem-vermelha: #E57373;
  --tinta-primaria: #1D56A5;
  --texto-grafite: #1E293B;
  --borda-card: #E2D9C2;
  --fonte-ui: 'Inter', system-ui, sans-serif;
  --fonte-manuscrita: 'Kalam', cursive;
}

.folha-caderno {
  background-color: var(--papel-creme);
  background-image: repeating-linear-gradient(
    to bottom,
    transparent 0px,
    transparent 31px,
    var(--pauta-azul) 31px,
    var(--pauta-azul) 32px
  );
  border-left: 2px solid var(--margem-vermelha);
  font-family: var(--fonte-ui);
}
```

---

## 3. As 3 Camadas na Prática (`entidades/` → `gateways/` → `ui/` com React Query)

### Camada 1: `entidades/Lembrete.tsx` (com comportamento que retorna TSX)
```tsx
import { Calendar, AlertCircle } from 'lucide-react';
import type { ReactNode } from 'react';

export type TipoLembrete = 'Prova' | 'Revisao' | 'Entrega' | 'Lista';

export class Lembrete {
  constructor(
    public readonly id: string,
    public readonly titulo: string,
    public readonly dataEvento: Date,
    public readonly tipo: TipoLembrete,
    public readonly descricao: string
  ) {}

  diasRestantes(): number {
    return Math.ceil((this.dataEvento.getTime() - Date.now()) / 86_400_000);
  }

  renderizarBadgeTipo(): ReactNode {
    const urgente = this.tipo === 'Prova';
    return (
      <span className={`inline-flex items-center gap-1 px-2 py-0.5 rounded-full text-xs font-medium ${urgente ? 'bg-red-100 text-red-700' : 'bg-blue-100 text-blue-700'}`}>
        {urgente ? <AlertCircle size={14} /> : <Calendar size={14} />}
        {this.tipo}
      </span>
    );
  }
}
```

### Camada 2: `gateways/lembreteGateway.ts` (API REST retornando instâncias de `Lembrete`)
```ts
import { Lembrete, type TipoLembrete } from '../entidades/Lembrete';

export async function listarLembretesGateway(token: string): Promise<Lembrete[]> {
  const res = await fetch(`${import.meta.env.VITE_API_URL}/api/v1/lembretes`, {
    headers: { Authorization: `Bearer ${token}` },
  });
  if (!res.ok) throw new Error(`Erro HTTP ${res.status}`);
  const lista: Array<{ id: string; titulo: string; dataEvento: string; tipo: TipoLembrete; descricao: string }> = await res.json();
  return lista.map((i) => new Lembrete(i.id, i.titulo, new Date(i.dataEvento), i.tipo, i.descricao));
}
```

### Camada 3: `ui/queries/useLembretes.ts` (TanStack React Query)
```ts
import { useQuery } from '@tanstack/react-query';
import { listarLembretesGateway } from '../../gateways/lembreteGateway';

export function useLembretes(token: string) {
  return useQuery({
    queryKey: ['lembretes'],
    queryFn: () => listarLembretesGateway(token),
    enabled: Boolean(token),
  });
}
```

---

## 4. Canvas Manuscrito com Excalidraw (Galaxy Tab S6 + S Pen)

Toolbar enxuta com **3 botões** (`Caneta` [botão lateral da S Pen = borracha], `Marca-texto` e `LaTeX`) e exportação PNG para envio ao OCR Multimodal:

```tsx
// funcionalidades/estudo/CanvasCaderno.tsx
import { useRef, useState } from 'react';
import { Excalidraw, exportToBlob } from '@excalidraw/excalidraw';
import { PenTool, Highlighter, Sigma } from 'lucide-react';
import type { ExcalidrawImperativeAPI } from '@excalidraw/excalidraw/types/types';

type FerramentaAtiva = 'caneta' | 'marca-texto';

export function CanvasCaderno({ aoAbrirLatex, aoExportarParaOcr }: {
  aoAbrirLatex: () => void;
  aoExportarParaOcr: (imagem: Blob) => void;
}) {
  const apiRef = useRef<ExcalidrawImperativeAPI | null>(null);
  const [ferramenta, setFerramenta] = useState<FerramentaAtiva>('caneta');

  const selecionarCaneta = () => {
    setFerramenta('caneta');
    apiRef.current?.setActiveTool({ type: 'freedraw' });
  };

  const selecionarMarcaTexto = () => {
    setFerramenta('marca-texto');
    apiRef.current?.setActiveTool({ type: 'freedraw' });
  };

  const capturarParaOcr = async () => {
    if (!apiRef.current) return;
    const blob = await exportToBlob({
      elements: apiRef.current.getSceneElements(),
      appState: { exportBackground: true, viewBackgroundColor: '#FDF8EC' },
      files: apiRef.current.getFiles(),
      mimeType: 'image/png',
    });
    aoExportarParaOcr(blob);
  };

  return (
    <div className="flex flex-col h-full gap-3">
      <div className="flex-1 rounded-xl border border-[#E2D9C2] overflow-hidden">
        <Excalidraw
          excalidrawAPI={(api) => { apiRef.current = api; }}
          UIOptions={{ canvasActions: { toggleTheme: false, loadScene: false } }}
        />
      </div>

      {/* Toolbar enxuta: Caneta (botão S Pen = borracha), Marca-texto e LaTeX */}
      <div className="flex items-center justify-between px-4 py-2 rounded-xl bg-[#F8F1DF] border border-[#D9CEB4]">
        <div className="flex items-center gap-2">
          <button
            onClick={selecionarCaneta}
            className={`flex items-center gap-2 px-3 py-2 rounded-lg ${ferramenta === 'caneta' ? 'bg-[#1D56A5] text-white' : 'bg-white'}`}
            title="Botão lateral da S Pen atua como borracha"
          >
            <PenTool size={18} />
            <span>Caneta</span>
          </button>

          <button
            onClick={selecionarMarcaTexto}
            className={`flex items-center gap-2 px-3 py-2 rounded-lg ${ferramenta === 'marca-texto' ? 'bg-[#F59E0B] text-white' : 'bg-white'}`}
          >
            <Highlighter size={18} />
            <span>Marca-texto</span>
          </button>

          <button onClick={aoAbrirLatex} className="flex items-center gap-2 px-3 py-2 rounded-lg bg-white">
            <Sigma size={18} />
            <span>LaTeX</span>
          </button>
        </div>

        <button onClick={capturarParaOcr} className="px-4 py-2 rounded-lg bg-[#1D56A5] text-white font-medium">
          Corrigir com OCR
        </button>
      </div>
    </div>
  );
}
```

---

## 5. Hook de Transcrição de Áudio (Web Speech API — Método Feynman)

```ts
// funcionalidades/feynman/useTranscricaoVoz.ts
import { useRef, useState } from 'react';

export function useTranscricaoVoz() {
  const [gravando, setGravando] = useState(false);
  const [transcricao, setTranscricao] = useState('');
  const reconhecimentoRef = useRef<SpeechRecognition | null>(null);

  const iniciar = () => {
    const SpeechAPI = window.SpeechRecognition || window.webkitSpeechRecognition;
    if (!SpeechAPI) return;

    const rec = new SpeechAPI();
    rec.lang = 'pt-BR';
    rec.continuous = true;
    rec.interimResults = true;
    rec.onresult = (evento) => {
      const texto = Array.from(evento.results).map((r) => r[0].transcript).join(' ');
      setTranscricao(texto);
    };
    rec.onend = () => setGravando(false);
    reconhecimentoRef.current = rec;
    rec.start();
    setGravando(true);
  };

  const parar = () => {
    reconhecimentoRef.current?.stop();
    setGravando(false);
  };

  return { gravando, transcricao, setTranscricao, iniciar, parar };
}
```
