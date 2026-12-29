import { FileText } from 'lucide-react';

export function CourseCurationPage() {
  return (
    <section className="space-y-4">
      <div className="flex items-center gap-3">
        <FileText className="h-6 w-6 text-notebook-accent" aria-hidden="true" />
        <h1 className="text-2xl font-bold text-notebook-ink">
          Curadoria de Planos & Listas
        </h1>
      </div>
      <p className="text-sm text-notebook-graphite">
        Importação de planos de ensino, listas de exercícios e materiais de referência.
      </p>
    </section>
  );
}
