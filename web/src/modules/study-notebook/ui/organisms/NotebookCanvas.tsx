import { useState } from 'react';
import { Excalidraw } from '@excalidraw/excalidraw';
import { Highlighter, PenTool, Sigma } from 'lucide-react';
import { Button } from '@shared/ui/atoms/Button';

export type NotebookTool = 'pen' | 'highlighter' | 'latex';

export interface NotebookCanvasProps {
  title?: string;
  heightClass?: string;
}

/**
 * Excalidraw canvas optimized for Samsung Galaxy Tab S6 + S Pen:
 * lean toolbar (Pen [side button = eraser], Highlighter, LaTeX).
 */
export function NotebookCanvas({
  title = 'Folha de Anotações',
  heightClass = 'h-[520px]',
}: NotebookCanvasProps) {
  const [activeTool, setActiveTool] = useState<NotebookTool>('pen');

  return (
    <div className="rounded-xl border border-notebook-rule bg-white/90 shadow-sm overflow-hidden">
      <div className="flex flex-wrap items-center justify-between gap-2 border-b border-notebook-rule bg-notebook-paper/80 px-3 py-2">
        <span className="font-handwritten text-lg font-bold text-notebook-ink">
          {title}
        </span>

        <div
          className="flex items-center gap-1.5"
          role="toolbar"
          aria-label="Ferramentas da S Pen"
        >
          <Button
            variant={activeTool === 'pen' ? 'primary' : 'secondary'}
            size="sm"
            icon={PenTool}
            onClick={() => setActiveTool('pen')}
          >
            Caneta
          </Button>
          <Button
            variant={activeTool === 'highlighter' ? 'primary' : 'secondary'}
            size="sm"
            icon={Highlighter}
            onClick={() => setActiveTool('highlighter')}
          >
            Marca-texto
          </Button>
          <Button
            variant={activeTool === 'latex' ? 'primary' : 'secondary'}
            size="sm"
            icon={Sigma}
            onClick={() => setActiveTool('latex')}
          >
            LaTeX
          </Button>
        </div>
      </div>

      <div className={`w-full ${heightClass}`}>
        <Excalidraw
          langCode="pt-BR"
          initialData={{
            appState: {
              viewBackgroundColor: '#FDF8EC',
              currentItemStrokeColor:
                activeTool === 'highlighter' ? '#FACC15' : '#1E293B',
            },
          }}
          UIOptions={{
            canvasActions: {
              changeViewBackgroundColor: false,
              loadScene: false,
              toggleTheme: false,
            },
          }}
        />
      </div>
    </div>
  );
}
