import { GraduationCap } from 'lucide-react';

export function CurriculumCatalogPage() {
  return (
    <section className="space-y-4">
      <div className="flex items-center gap-3">
        <GraduationCap className="h-6 w-6 text-notebook-accent" aria-hidden="true" />
        <h1 className="text-2xl font-bold text-notebook-ink">
          Catálogo Curricular
        </h1>
      </div>
      <p className="text-sm text-notebook-graphite">
        Estrutura curricular, ementas e pré-requisitos das disciplinas.
      </p>
    </section>
  );
}
