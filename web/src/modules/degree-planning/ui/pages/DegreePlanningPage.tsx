import { History } from 'lucide-react';

export function DegreePlanningPage() {
  return (
    <section className="space-y-4">
      <div className="flex items-center gap-3">
        <History className="h-6 w-6 text-notebook-accent" aria-hidden="true" />
        <h1 className="text-2xl font-bold text-notebook-ink">
          Planejamento & Integralização
        </h1>
      </div>
      <p className="text-sm text-notebook-graphite">
        Acompanhamento de integralização curricular, histórico e metas do semestre.
      </p>
    </section>
  );
}
