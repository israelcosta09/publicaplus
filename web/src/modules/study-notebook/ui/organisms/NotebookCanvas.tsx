import { useEffect, useMemo, useRef, useState } from 'react';
import {
  convertToExcalidrawElements,
  Excalidraw,
  exportToBlob,
} from '@excalidraw/excalidraw';
import { Eraser, Highlighter, PenTool, Sigma, Trash2 } from 'lucide-react';
import { Button } from '@shared/ui/atoms/Button';

export type NotebookTool = 'pen' | 'highlighter' | 'eraser' | 'latex';

function formatLatexForCanvas(raw: string): string {
  return raw
    .replace(/\\n/g, '\n')
    .replace(/\\text\{([^}]*)\}/g, '$1')
    .replace(/\\mathrm\{([^}]*)\}/g, '$1')
    .replace(/\\mathbf\{([^}]*)\}/g, '$1')
    .replace(/\\quad|\\qquad/g, '  ')
    .replace(/\\[,;:!]/g, ' ')
    .replace(/\[\d+pt\]/g, '')
    .replace(/\\begin\{[^}]+\}(\{[^}]*\})?/g, '')
    .replace(/\\end\{[^}]+\}/g, '')
    .replace(/\\hline/g, '----------------')
    .replace(/\\\\/g, '\n')
    .replace(/&/g, ' | ')
    .replace(/\\Leftrightarrow/g, '⇔')
    .replace(/\\Rightarrow/g, '⇒')
    .replace(/\\Leftarrow/g, '⇐')
    .replace(/\\leftrightarrow|\\iff/g, '↔')
    .replace(/\\rightarrow|\\to\b|\\implies/g, '→')
    .replace(/\\leftarrow/g, '←')
    .replace(/\\equiv/g, '≡')
    .replace(/\\neg|\\lnot/g, '¬')
    .replace(/\\lor|\\vee/g, '∨')
    .replace(/\\land|\\wedge/g, '∧')
    .replace(/\\forall/g, '∀')
    .replace(/\\exists/g, '∃')
    .replace(/\\cup/g, '∪')
    .replace(/\\cap/g, '∩')
    .replace(/\\subseteq/g, '⊆')
    .replace(/\\subset/g, '⊂')
    .replace(/\\notin/g, '∉')
    .replace(/\\emptyset|\\varnothing/g, '∅')
    .replace(/\\nabla/g, '∇')
    .replace(/\\partial/g, '∂')
    .replace(/\\int/g, '∫')
    .replace(/\\sum/g, '∑')
    .replace(/\\sqrt/g, '√')
    .replace(/\\infty/g, '∞')
    .replace(/\\pi/g, 'π')
    .replace(/\\lambda/g, 'λ')
    .replace(/\\theta/g, 'θ')
    .replace(/\\alpha/g, 'α')
    .replace(/\\beta/g, 'β')
    .replace(/\\Delta/g, 'Δ')
    .replace(/\\cdot/g, '·')
    .replace(/\\times/g, '×')
    .replace(/\\le\b|\\leq/g, '≤')
    .replace(/\\ge\b|\\geq/g, '≥')
    .replace(/\\neq|\\ne\b/g, '≠')
    .replace(/\\approx/g, '≈')
    .replace(/\\in\b/g, '∈')
    .replace(/\\mathbb\{N\}/g, 'ℕ')
    .replace(/\\mathbb\{Z\}/g, 'ℤ')
    .replace(/\\mathbb\{Q\}/g, 'ℚ')
    .replace(/\\mathbb\{R\}/g, 'ℝ')
    .replace(/\\mathbb\{C\}/g, 'ℂ')
    .replace(/\\frac\{([^}]+)\}\{([^}]+)\}/g, '($1)/($2)');
}

export interface NotebookCanvasProps {
  title?: string;
  heightClass?: string;
  initialSceneJson?: string;
  extraToolbarAction?: React.ReactNode;
  onOpenLatex?: () => void;
  onSceneChange?: (sceneJson: string) => void;
  onExportImageReady?: (exporter: () => Promise<string | null>) => void;
  onInsertLatexReady?: (inserter: (formula: string) => void) => void;
}

/**
 * Excalidraw canvas optimized for Samsung Galaxy Tab S6 + S Pen:
 * lean toolbar (Pen [side button = eraser], Highlighter, LaTeX).
 */
export function NotebookCanvas({
  title = 'Folha de Anotações',
  heightClass = 'h-[480px]',
  initialSceneJson,
  extraToolbarAction,
  onOpenLatex,
  onSceneChange,
  onExportImageReady,
  onInsertLatexReady,
}: NotebookCanvasProps) {
  const [activeTool, setActiveTool] = useState<NotebookTool>('pen');
  const activeToolRef = useRef<NotebookTool>('pen');
  const lastDrawToolRef = useRef<'pen' | 'highlighter'>('pen');
  const prevHoverButtonPressedRef = useRef(false);
  const lastToggleAtRef = useRef(0);
  const canvasContainerRef = useRef<HTMLDivElement | null>(null);
  const excalidrawApiRef = useRef<any>(null);
  const lastSerializedRef = useRef<string>('');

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

  useEffect(() => {
    const api = excalidrawApiRef.current;
    if (!api) return;
    const serialized = JSON.stringify({ elements: initialElements });
    if (serialized === lastSerializedRef.current) return;
    lastSerializedRef.current = serialized;
    api.updateScene({ elements: initialElements });
  }, [initialElements]);

  const applyPenTool = () => {
    setActiveTool('pen');
    activeToolRef.current = 'pen';
    lastDrawToolRef.current = 'pen';
    const api = excalidrawApiRef.current;
    if (api) {
      api.setActiveTool({ type: 'freedraw' });
      api.updateScene({
        appState: {
          currentItemStrokeColor: '#1E293B',
          currentItemStrokeWidth: 1,
          currentItemOpacity: 100,
        },
      });
    }
  };

  const applyHighlighterTool = () => {
    setActiveTool('highlighter');
    activeToolRef.current = 'highlighter';
    lastDrawToolRef.current = 'highlighter';
    const api = excalidrawApiRef.current;
    if (api) {
      api.setActiveTool({ type: 'freedraw' });
      api.updateScene({
        appState: {
          currentItemStrokeColor: '#FACC15',
          currentItemStrokeWidth: 4,
          currentItemOpacity: 40,
        },
      });
    }
  };

  const applyEraserTool = () => {
    setActiveTool('eraser');
    activeToolRef.current = 'eraser';
    const api = excalidrawApiRef.current;
    if (api) {
      api.setActiveTool({ type: 'eraser' });
    }
  };

  const handleClearCanvas = () => {
    const api = excalidrawApiRef.current;
    if (!api) return;
    api.updateScene({ elements: [] });
    const emptyJson = JSON.stringify({ elements: [] });
    lastSerializedRef.current = emptyJson;
    onSceneChange?.(emptyJson);
  };

  const restorePreferredDrawTool = () => {
    if (activeToolRef.current === 'highlighter') {
      applyHighlighterTool();
    } else if (activeToolRef.current === 'eraser') {
      applyEraserTool();
    } else {
      applyPenTool();
    }
  };

  const isSPenEraserEvent = (event: React.PointerEvent<HTMLDivElement>) =>
    event.pointerType === 'pen' &&
    (event.button === 5 ||
      event.button === 2 ||
      (event.buttons & 32) === 32 ||
      (event.buttons & 2) === 2);

  const handlePointerInteraction = (event: React.PointerEvent<HTMLDivElement>) => {
    const api = excalidrawApiRef.current;
    if (!api) return;

    // Reset hover latch whenever the pen touches the screen so the next hover click always toggles cleanly
    if (event.pointerType === 'pen') {
      prevHoverButtonPressedRef.current = false;
      restorePreferredDrawTool();
      return;
    }

    // Finger touch on tablet pans the notebook smoothly without needing to tap the Hand tool
    if (event.pointerType === 'touch') {
      api.setActiveTool({ type: 'hand' });
    }
  };

  const handlePointerMoveCapture = (event: React.PointerEvent<HTMLDivElement>) => {
    if (event.pointerType === 'pen' && event.pressure === 0) {
      const isPressed = event.buttons === 1 || isSPenEraserEvent(event);
      if (isPressed && !prevHoverButtonPressedRef.current) {
        const now = Date.now();
        if (now - lastToggleAtRef.current < 250) return;
        lastToggleAtRef.current = now;
        prevHoverButtonPressedRef.current = true;
        if (activeToolRef.current === 'eraser') {
          if (lastDrawToolRef.current === 'highlighter') {
            applyHighlighterTool();
          } else {
            applyPenTool();
          }
        } else {
          applyEraserTool();
        }
      } else if (!isPressed && prevHoverButtonPressedRef.current) {
        prevHoverButtonPressedRef.current = false;
      }
    }
  };

  const handleLatexClick = () => {
    setActiveTool('latex');
    onOpenLatex?.();
  };

  const handleApiReady = (api: any) => {
    excalidrawApiRef.current = api;
    api.setActiveTool({ type: 'freedraw' });
    api.updateScene({
      ...(initialElements.length > 0 ? { elements: initialElements } : {}),
      appState: {
        currentItemStrokeColor: '#1E293B',
        currentItemStrokeWidth: 2,
        currentItemOpacity: 100,
      },
    });
    if (initialElements.length > 0) {
      lastSerializedRef.current = JSON.stringify({ elements: initialElements });
    }

    if (onInsertLatexReady) {
      onInsertLatexReady((formula: string) => {
        const current = api.getSceneElements?.() ?? [];
        const activeTexts = current.filter(
          (el: any) => el.type === 'text' && !el.isDeleted
        );
        const pretty = formatLatexForCanvas(formula).trim();

        // Keep all Tutor notes stacked cleanly at fixed left margin x=80 without zooming out
        const baseX = 80;
        const nextY =
          activeTexts.length > 0
            ? Math.max(
                ...activeTexts.map(
                  (el: any) => (el.y ?? 80) + (el.height ?? 36)
                )
              ) + 28
            : 80;

        const newElements = convertToExcalidrawElements([
          {
            type: 'text',
            x: baseX,
            y: nextY,
            text: pretty,
            fontSize: 22,
            fontFamily: 3,
            strokeColor: '#1D4ED8',
          },
        ]);
        const merged = [...current, ...newElements];
        api.updateScene({ elements: merged });
        onSceneChange?.(JSON.stringify({ elements: merged }));
      });
    }

    if (onExportImageReady) {
      onExportImageReady(async () => {
        const elements = api.getSceneElements?.() ?? [];
        if (!elements.length) return null;
        const blob = await exportToBlob({
          elements,
          appState: {
            ...api.getAppState?.(),
            exportBackground: true,
            viewBackgroundColor: '#FDF8EC',
          },
          files: api.getFiles?.() ?? null,
          mimeType: 'image/png',
        });
        return new Promise<string>((resolve, reject) => {
          const reader = new FileReader();
          reader.onload = () => resolve(String(reader.result ?? ''));
          reader.onerror = () => reject(new Error('Failed to export canvas'));
          reader.readAsDataURL(blob);
        });
      });
    }
  };

  return (
    <div className="rounded-xl border border-notebook-rule bg-white/90 shadow-sm overflow-hidden">
      <div className="flex items-center justify-between gap-2 border-b border-notebook-rule bg-notebook-paper/70 px-3 py-2">
        <span className="truncate font-handwritten text-base font-bold text-notebook-ink">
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
            title="Caneta (botão S Pen = borracha)"
            onClick={applyPenTool}
          >
            Caneta
          </Button>
          <Button
            variant={activeTool === 'highlighter' ? 'primary' : 'secondary'}
            size="sm"
            icon={Highlighter}
            onClick={applyHighlighterTool}
          >
            Marca-texto
          </Button>
          <Button
            variant={activeTool === 'eraser' ? 'primary' : 'secondary'}
            size="sm"
            icon={Eraser}
            onClick={applyEraserTool}
            title="Borracha"
          >
            Borracha
          </Button>
          <Button
            variant={activeTool === 'latex' ? 'primary' : 'secondary'}
            size="sm"
            icon={Sigma}
            onClick={handleLatexClick}
          >
            LaTeX
          </Button>
          <Button
            variant="secondary"
            size="sm"
            icon={Trash2}
            onClick={handleClearCanvas}
            title="Limpar todo o quadro"
          >
            Limpar
          </Button>
          {extraToolbarAction}
        </div>
      </div>

      <style>{`
        .publicaplus-clean-canvas .App-menu_left,
        .publicaplus-clean-canvas .App-menu__left,
        .publicaplus-clean-canvas .layer-ui__library,
        .publicaplus-clean-canvas .library-button,
        .publicaplus-clean-canvas .default-sidebar-trigger {
          display: none !important;
        }
      `}</style>

      <div
        ref={canvasContainerRef}
        className={`publicaplus-clean-canvas relative w-full min-w-0 overflow-hidden touch-none ${heightClass}`}
        onPointerDownCapture={handlePointerInteraction}
        onPointerMoveCapture={handlePointerMoveCapture}
        onContextMenu={(e) => e.preventDefault()}
      >
        <Excalidraw
          excalidrawAPI={handleApiReady}
          langCode="pt-BR"
          initialData={{
            elements: initialElements,
            appState: {
              viewBackgroundColor: '#FDF8EC',
              currentItemStrokeColor: '#1E293B',
              currentItemStrokeWidth: 1,
              currentItemOpacity: 100,
            },
          }}
          onChange={(elements) => {
            if (!onSceneChange) return;
            const serialized = JSON.stringify({ elements });
            if (elements.length === 0 && initialElements.length > 0 && !lastSerializedRef.current) {
              return;
            }
            if (serialized === lastSerializedRef.current) {
              return;
            }
            lastSerializedRef.current = serialized;
            onSceneChange(serialized);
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
