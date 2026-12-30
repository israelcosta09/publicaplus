import { useMemo, useState } from 'react';
import { Excalidraw } from '@excalidraw/excalidraw';
import { Highlighter, PenTool, Sigma } from 'lucide-react';
import { Button } from '@shared/ui/atoms/Button';

export type NotebookTool = 'pen' | 'highlighter' | 'latex';

export interface NotebookCanvasProps {
  title?: string;
  heightClass?: string;
  initialSceneJson?: string;
  onOpenLatex?: () => void;
  onSceneChange?: (sceneJson: string) => void;
}

/**
 * Excalidraw canvas optimized for Samsung Galaxy Tab S6 + S Pen:
 * lean toolbar (Pen [side button = eraser], Highlighter, LaTeX).
 */
export function NotebookCanvas({
  title = 'Folha de Anotações',
  heightClass = 'h-[480px]',
  initialSceneJson,
  onOpenLatex,
  onSceneChange,
}: NotebookCanvasProps) {
  const [activeTool, setActiveTool] = useState<NotebookTool>('pen');

  const initialElements = useMemo(() => {
    if (!initialSceneJson) {
      return [];
    }
    try {
      const parsed = JSON.parse(initialSceneJson);
      return Array.isArray(parsed?.elements) ? parsed.elements : [];
    } catch {
      return [];
    }
  }, [initialSceneJson]);

  const handleLatexClick = () => {
    setActiveTool('latex');
    onOpenLatex?.();
  };

  return (
    <div className="rounded-xl border border-notebook-rule bg-white/90 shadow-sm overflow-hidden">
      <div className="flex flex-wrap items-center justify-between gap-2 border-b border-notebook-rule bg-notebook-paper/80 px-3 py-2">
        <div className="flex flex-wrap items-center gap-2">
          <span className="font-handwritten text-lg font-bold text-notebook-ink">
            {title}
          </span>
          <span className="rounded-full border border-notebook-rule bg-white/80 px-2 py-0.5 text-[11px] font-medium text-slate-600">
            botão S Pen = borracha
          </span>
        </div>

        <div
          className="flex items-center gap-1.5"
          role="toolbar"
          aria-label="Ferramentas da S Pen"
        >
          <Button
            variant={activeTool === 'pen' ? 'primary' : 'secondary'}
            size="sm"
            icon={PenTool}
            title="Caneta (botão S Pen = borracha)"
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
            onClick={handleLatexClick}
          >
            LaTeX
          </Button>
        </div>
      </div>

      <div className={`relative w-full min-w-0 overflow-hidden ${heightClass}`}>
        <Excalidraw
          langCode="pt-BR"
          initialData={{
            elements: initialElements,
            appState: {
              viewBackgroundColor: '#FDF8EC',
              currentItemStrokeColor:
                activeTool === 'highlighter' ? '#FACC15' : '#1E293B',
            },
          }}
          onChange={(elements) => {
            if (onSceneChange) {
              onSceneChange(JSON.stringify({ elements }));
            }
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
