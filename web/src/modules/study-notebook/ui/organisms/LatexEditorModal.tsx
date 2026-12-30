import { useState } from 'react';
import { Sigma, X } from 'lucide-react';
import { Button } from '@shared/ui/atoms/Button';

const LATEX_SHORTCUTS = [
  { label: '\\frac', snippet: '\\frac{a}{b}' },
  { label: '\\partial', snippet: '\\partial ' },
  { label: '\\int', snippet: '\\int_{a}^{b} ' },
  { label: '\\nabla', snippet: '\\nabla f(x,y) = (2xy, x^2+3)' },
] as const;

export interface LatexEditorModalProps {
  isOpen: boolean;
  onClose: () => void;
  onInsert: (formula: string) => void;
}

export function LatexEditorModal({
  isOpen,
  onClose,
  onInsert,
}: LatexEditorModalProps) {
  const [formula, setFormula] = useState('\\nabla f(x,y) = (2xy, x^2+3)');

  if (!isOpen) {
    return null;
  }

  const handleAppendShortcut = (snippet: string) => {
    setFormula((prev) => (prev.trim().length === 0 ? snippet : `${prev} ${snippet}`));
  };

  const handleSubmit = (event: React.FormEvent) => {
    event.preventDefault();
    const trimmed = formula.trim();
    if (!trimmed) {
      return;
    }
    onInsert(trimmed);
    setFormula('');
    onClose();
  };

  return (
    <div
      className="fixed inset-0 z-50 flex items-center justify-center bg-slate-900/40 p-4 backdrop-blur-[1px]"
      role="dialog"
      aria-modal="true"
      aria-labelledby="latex-editor-modal-title"
    >
      <div className="w-full max-w-lg rounded-xl border border-notebook-rule bg-notebook-paper shadow-xl">
        <div className="flex items-center justify-between border-b border-notebook-rule px-4 py-3">
          <div className="flex items-center gap-2">
            <Sigma className="h-5 w-5 text-notebook-accent" aria-hidden="true" />
            <h2
              id="latex-editor-modal-title"
              className="text-base font-semibold text-notebook-ink"
            >
              Editor LaTeX
            </h2>
          </div>
          <button
            type="button"
            onClick={onClose}
            aria-label="Fechar editor LaTeX"
            className="rounded-lg p-1.5 text-slate-500 hover:bg-white/80 hover:text-notebook-ink"
          >
            <X className="h-4 w-4" aria-hidden="true" />
          </button>
        </div>

        <form onSubmit={handleSubmit} className="space-y-4 p-4">
          <div className="space-y-1.5">
            <span className="text-xs font-medium uppercase tracking-wide text-slate-600">
              Atalhos rápidos
            </span>
            <div className="flex flex-wrap gap-2">
              {LATEX_SHORTCUTS.map((shortcut) => (
                <button
                  key={shortcut.label}
                  type="button"
                  onClick={() => handleAppendShortcut(shortcut.snippet)}
                  className="rounded-md border border-notebook-rule bg-white px-2.5 py-1 font-mono text-xs font-medium text-notebook-ink hover:bg-slate-50"
                >
                  {shortcut.label}
                </button>
              ))}
            </div>
          </div>

          <div className="space-y-1.5">
            <label
              htmlFor="latex-formula-input"
              className="block text-sm font-medium text-notebook-ink"
            >
              Fórmula LaTeX
            </label>
            <textarea
              id="latex-formula-input"
              rows={3}
              value={formula}
              onChange={(event) => setFormula(event.target.value)}
              placeholder="Ex.: \nabla f(x,y) = (2xy, x^2+3)"
              className="w-full rounded-lg border border-notebook-rule bg-white px-3 py-2 font-mono text-sm text-notebook-ink focus:border-notebook-accent focus:outline-none focus:ring-2 focus:ring-notebook-accent/20"
            />
          </div>

          <div className="rounded-lg border border-dashed border-notebook-rule bg-white/80 p-3">
            <span className="block text-[11px] font-medium uppercase tracking-wide text-slate-500">
              Pré-visualização na folha
            </span>
            <p className="mt-1 break-all font-mono text-sm font-semibold text-notebook-ink">
              {formula.trim() || 'Digite uma fórmula acima...'}
            </p>
          </div>

          <div className="flex items-center justify-end gap-2 pt-1">
            <Button type="button" variant="secondary" size="sm" onClick={onClose}>
              Cancelar
            </Button>
            <Button
              type="submit"
              variant="primary"
              size="sm"
              icon={Sigma}
              disabled={formula.trim().length === 0}
            >
              Inserir na folha
            </Button>
          </div>
        </form>
      </div>
    </div>
  );
}
