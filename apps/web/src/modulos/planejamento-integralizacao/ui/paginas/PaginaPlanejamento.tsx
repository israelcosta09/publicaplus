import { History } from 'lucide-react';

export function PaginaPlanejamento() {
  return (
    <section className="space-y-4">
      <div className="flex items-center gap-3">
        <History className="h-6 w-6 text-caderno-destaque" aria-hidden="true" />
        <h1 className="text-2xl font-bold text-caderno-tinta">
          Planejamento & Integralização
        </h1>
      </div>
      <p className="text-sm text-caderno-grafite">
        Acompanhamento de integralização curricular, histórico e metas do semestre.
      </p>
    </section>
  );
}
