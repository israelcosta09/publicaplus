import { useState } from 'react';
import { Link } from '@tanstack/react-router';
import {
  ArrowLeft,
  ArrowRight,
  History,
  Loader2,
  RotateCcw,
} from 'lucide-react';
import {
  useAdjustmentHistory,
  useUndoLastAdjustment,
} from '../queries/useDegreePlan';

export function AdjustmentHistoryPage() {
  const { data: history = [], isLoading, isError } = useAdjustmentHistory();
  const undoMutation = useUndoLastAdjustment();
  const [undoFeedback, setUndoFeedback] = useState<string | null>(null);

  async function handleUndo() {
    setUndoFeedback(null);
    try {
      await undoMutation.mutateAsync();
      setUndoFeedback('Último ajuste desfeito com sucesso (LIFO).');
    } catch {
      // Erro exibido via undoMutation.isError
    }
  }

  return (
    <section className="space-y-6">
      <header className="flex flex-col gap-4 border-b border-notebook-line pb-4 sm:flex-row sm:items-center sm:justify-between">
        <div>
          <div className="flex items-center gap-2.5">
            <History className="h-6 w-6 text-notebook-accent" aria-hidden="true" />
            <h1 className="text-2xl font-bold text-notebook-ink">
              Histórico de Ajustes
            </h1>
          </div>
          <p className="mt-1 text-sm text-notebook-graphite">
            Registro cronológico de realocações automáticas e reversões na sua matriz curricular.
          </p>
        </div>

        <div className="flex flex-wrap items-center gap-2.5">
          <Link
            to="/planning"
            className="inline-flex items-center gap-1.5 rounded-lg border border-notebook-line bg-white/80 px-3.5 py-2 text-sm font-semibold text-notebook-ink transition hover:bg-white"
          >
            <ArrowLeft className="h-4 w-4" aria-hidden="true" />
            Voltar à Matriz
          </Link>

          <button
            type="button"
            onClick={handleUndo}
            disabled={history.length === 0 || undoMutation.isPending}
            className="inline-flex items-center gap-2 rounded-lg border border-amber-400 bg-amber-50 px-4 py-2 text-sm font-semibold text-amber-900 shadow-xs transition hover:bg-amber-100 disabled:cursor-not-allowed disabled:opacity-50"
          >
            {undoMutation.isPending ? (
              <Loader2 className="h-4 w-4 animate-spin" aria-hidden="true" />
            ) : (
              <RotateCcw className="h-4 w-4" aria-hidden="true" />
            )}
            Desfazer Último Ajuste (LIFO)
          </button>
        </div>
      </header>

      {undoFeedback && (
        <div className="rounded-lg border border-emerald-300 bg-emerald-50 p-3 text-sm font-medium text-emerald-800">
          {undoFeedback}
        </div>
      )}

      {undoMutation.isError && (
        <div className="rounded-lg border border-red-300 bg-red-50 p-3 text-sm font-medium text-red-800">
          Não foi possível desfazer o último ajuste. Tente novamente.
        </div>
      )}

      {isLoading ? (
        <div className="flex items-center justify-center py-12 text-notebook-graphite">
          <Loader2 className="mr-2 h-5 w-5 animate-spin text-notebook-accent" aria-hidden="true" />
          <span>Carregando histórico de ajustes...</span>
        </div>
      ) : isError ? (
        <div className="rounded-xl border border-red-300 bg-red-50 p-5 text-sm text-red-800">
          Erro ao carregar o histórico de ajustes.
        </div>
      ) : history.length === 0 ? (
        <div className="rounded-xl border border-dashed border-notebook-line bg-white/75 p-10 text-center text-sm text-notebook-graphite">
          Nenhum ajuste ou realocação registrado até o momento.
        </div>
      ) : (
        <div className="overflow-x-auto rounded-xl border border-notebook-line bg-[#FDF8EC] shadow-sm">
          <table className="w-full border-collapse text-left text-sm">
            <thead>
              <tr className="border-b-2 border-notebook-line bg-white/70 text-xs font-bold uppercase tracking-wide text-notebook-graphite">
                <th className="px-4 py-3">Data / Hora</th>
                <th className="px-4 py-3">Ação</th>
                <th className="px-4 py-3">Disciplina</th>
                <th className="px-4 py-3">Motivo</th>
                <th className="px-4 py-3">Realocação</th>
                <th className="px-4 py-3">Detalhes</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-notebook-line/80">
              {history.map((item) => (
                <tr key={item.id} className="transition hover:bg-white/60">
                  <td className="whitespace-nowrap px-4 py-3 text-xs text-notebook-graphite">
                    {item.formatCreatedAt()}
                  </td>
                  <td className="whitespace-nowrap px-4 py-3">
                    {item.renderActionBadge()}
                  </td>
                  <td className="px-4 py-3">
                    <div className="font-semibold text-notebook-ink">
                      {item.courseCode}
                    </div>
                    <div className="text-xs text-notebook-graphite">
                      {item.courseName}
                    </div>
                  </td>
                  <td className="whitespace-nowrap px-4 py-3 text-xs font-medium text-notebook-ink">
                    {item.getReasonLabel()}
                  </td>
                  <td className="whitespace-nowrap px-4 py-3 text-xs text-notebook-ink">
                    {item.originQuarter || item.targetQuarter ? (
                      <span className="inline-flex items-center gap-1.5 font-medium">
                        <span>{item.originQuarter ?? '—'}</span>
                        <ArrowRight className="h-3.5 w-3.5 text-notebook-accent" aria-hidden="true" />
                        <span>{item.targetQuarter ?? '—'}</span>
                      </span>
                    ) : (
                      '—'
                    )}
                  </td>
                  <td className="max-w-xs px-4 py-3 text-xs text-notebook-graphite">
                    {item.chainDetails ?? '—'}
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
    </section>
  );
}
