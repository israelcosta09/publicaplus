import { GraduationCap } from 'lucide-react';

export function PaginaCatalogoCurricular() {
  return (
    <section className="space-y-4">
      <div className="flex items-center gap-3">
        <GraduationCap className="h-6 w-6 text-caderno-destaque" aria-hidden="true" />
        <h1 className="text-2xl font-bold text-caderno-tinta">
          Catálogo Curricular
        </h1>
      </div>
      <p className="text-sm text-caderno-grafite">
        Estrutura curricular, ementas e pré-requisitos das disciplinas.
      </p>
    </section>
  );
}
