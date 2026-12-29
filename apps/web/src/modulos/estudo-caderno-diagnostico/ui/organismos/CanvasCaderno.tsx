import { useState } from 'react';
import { Excalidraw } from '@excalidraw/excalidraw';
import { Highlighter, PenTool, Sigma } from 'lucide-react';
import { Botao } from '@shared/ui/atomos/Botao';

export type FerramentaCaderno = 'caneta' | 'marca-texto' | 'latex';

export interface CanvasCadernoProps {
  titulo?: string;
  alturaClasse?: string;
}

/**
 * Canvas Excalidraw otimizado para Samsung Galaxy Tab S6 + S Pen:
 * toolbar enxuta (Caneta [botão lateral = borracha], Marca-texto, LaTeX).
 */
export function CanvasCaderno({
  titulo = 'Folha de Anotações',
  alturaClasse = 'h-[520px]',
}: CanvasCadernoProps) {
  const [ferramentaAtiva, setFerramentaAtiva] =
    useState<FerramentaCaderno>('caneta');

  return (
    <div className="rounded-xl border border-caderno-pauta bg-white/90 shadow-sm overflow-hidden">
      <div className="flex flex-wrap items-center justify-between gap-2 border-b border-caderno-pauta bg-caderno-papel/80 px-3 py-2">
        <span className="fonte-manuscrita text-lg font-bold text-caderno-tinta">
          {titulo}
        </span>

        <div className="flex items-center gap-1.5" role="toolbar" aria-label="Ferramentas da S Pen">
          <Botao
            variante={ferramentaAtiva === 'caneta' ? 'primario' : 'secundario'}
            tamanho="sm"
            icone={PenTool}
            onClick={() => setFerramentaAtiva('caneta')}
          >
            Caneta
          </Botao>
          <Botao
            variante={ferramentaAtiva === 'marca-texto' ? 'primario' : 'secundario'}
            tamanho="sm"
            icone={Highlighter}
            onClick={() => setFerramentaAtiva('marca-texto')}
          >
            Marca-texto
          </Botao>
          <Botao
            variante={ferramentaAtiva === 'latex' ? 'primario' : 'secundario'}
            tamanho="sm"
            icone={Sigma}
            onClick={() => setFerramentaAtiva('latex')}
          >
            LaTeX
          </Botao>
        </div>
      </div>

      <div className={`w-full ${alturaClasse}`}>
        <Excalidraw
          langCode="pt-BR"
          initialData={{
            appState: {
              viewBackgroundColor: '#FDF8EC',
              currentItemStrokeColor:
                ferramentaAtiva === 'marca-texto' ? '#FACC15' : '#1E293B',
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
