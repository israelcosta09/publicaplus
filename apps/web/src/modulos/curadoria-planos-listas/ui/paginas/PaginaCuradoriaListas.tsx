import { FileText } from 'lucide-react';

export function PaginaCuradoriaListas() {
  return (
    <section className="space-y-4">
      <div className="flex items-center gap-3">
        <FileText className="h-6 w-6 text-caderno-destaque" aria-hidden="true" />
        <h1 className="text-2xl font-bold text-caderno-tinta">
          Curadoria de Planos & Listas
        </h1>
      </div>
      <p className="text-sm text-caderno-grafite">
        Importação de planos de ensino, listas de exercícios e materiais de referência.
      </p>
    </section>
  );
}
