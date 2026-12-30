import { useState } from 'react';
import {
  AlertCircle,
  BookOpen,
  Calendar,
  Clock,
  FileText,
  Filter,
  GraduationCap,
  Hash,
  Layers,
  Loader2,
  Search,
  X,
} from 'lucide-react';
import {
  COURSE_CATEGORY_LABELS,
  type CatalogCourse,
  type CourseCategory,
  type OfferedQuarter,
} from '@modules/curriculum-catalog/entities/CatalogCourse';
import { useCatalogCourses } from '@modules/curriculum-catalog/ui/queries/useCatalogCourses';
import { CatalogCourseCard } from '@modules/curriculum-catalog/ui/molecules/CatalogCourseCard';

const CATEGORY_OPTIONS: Array<{ value: '' | CourseCategory; label: string }> = [
  { value: '', label: 'Todas as categorias' },
  { value: 'MANDATORY_BCT', label: COURSE_CATEGORY_LABELS.MANDATORY_BCT },
  { value: 'MANDATORY_AERO', label: COURSE_CATEGORY_LABELS.MANDATORY_AERO },
  { value: 'COMMON_ENGINEERING', label: COURSE_CATEGORY_LABELS.COMMON_ENGINEERING },
  { value: 'LIMITED_OPTION', label: COURSE_CATEGORY_LABELS.LIMITED_OPTION },
  { value: 'FREE_OPTION', label: COURSE_CATEGORY_LABELS.FREE_OPTION },
  { value: 'INTEGRATING_COMPONENT', label: COURSE_CATEGORY_LABELS.INTEGRATING_COMPONENT },
];

const QUARTER_OPTIONS: Array<{ value: '' | OfferedQuarter; label: string }> = [
  { value: '', label: 'Todos' },
  { value: 1, label: '1º Quad (.1)' },
  { value: 2, label: '2º Quad (.2)' },
  { value: 3, label: '3º Quad (.3)' },
];

export function CurriculumCatalogPage() {
  const [search, setSearch] = useState('');
  const [category, setCategory] = useState<'' | CourseCategory>('');
  const [offeredInQuarter, setOfferedInQuarter] = useState<'' | OfferedQuarter>('');
  const [selectedCourse, setSelectedCourse] = useState<CatalogCourse | null>(null);

  const { data: courses, isLoading, isError } = useCatalogCourses({
    search: search || undefined,
    category: category || undefined,
    offeredInQuarter: offeredInQuarter || undefined,
  });

  return (
    <section className="space-y-6">
      <header className="space-y-1">
        <div className="flex items-center gap-3">
          <GraduationCap className="h-6 w-6 text-notebook-accent" aria-hidden="true" />
          <h1 className="text-2xl font-bold text-notebook-ink">
            Catálogo UFABC
          </h1>
        </div>
        <p className="text-sm text-notebook-graphite">
          Consulte disciplinas, créditos T-P-E-I, quadrimestres de oferta, ementas e classificações por curso.
        </p>
      </header>

      <div className="rounded-xl border border-notebook-rule bg-white/80 p-4 shadow-sm space-y-4">
        <div className="grid gap-3 md:grid-cols-3">
          <label className="relative block md:col-span-2">
            <span className="sr-only">Buscar disciplina por código ou nome</span>
            <Search
              className="pointer-events-none absolute left-3 top-1/2 h-4 w-4 -translate-y-1/2 text-notebook-graphite"
              aria-hidden="true"
            />
            <input
              type="search"
              value={search}
              onChange={(event) => setSearch(event.target.value)}
              placeholder="Buscar por código ou nome (ex.: BCJ0204, Cálculo)..."
              className="w-full rounded-lg border border-notebook-rule bg-notebook-paper/60 py-2 pl-9 pr-3 text-sm text-notebook-ink placeholder:text-notebook-graphite/70 focus:border-notebook-accent focus:bg-white focus:outline-none focus:ring-2 focus:ring-notebook-accent/25"
            />
          </label>

          <label className="relative block">
            <span className="sr-only">Filtrar por categoria</span>
            <Filter
              className="pointer-events-none absolute left-3 top-1/2 h-4 w-4 -translate-y-1/2 text-notebook-graphite"
              aria-hidden="true"
            />
            <select
              value={category}
              onChange={(event) =>
                setCategory(event.target.value as '' | CourseCategory)
              }
              aria-label="Filtrar por categoria"
              className="w-full rounded-lg border border-notebook-rule bg-notebook-paper/60 py-2 pl-9 pr-3 text-sm text-notebook-ink focus:border-notebook-accent focus:bg-white focus:outline-none focus:ring-2 focus:ring-notebook-accent/25"
            >
              {CATEGORY_OPTIONS.map((option) => (
                <option key={option.label} value={option.value}>
                  {option.label}
                </option>
              ))}
            </select>
          </label>
        </div>

        <div className="flex flex-wrap items-center gap-2">
          <span className="inline-flex items-center gap-1.5 text-xs font-medium text-notebook-graphite">
            <Calendar className="h-3.5 w-3.5" aria-hidden="true" />
            Quadrimestre de oferta:
          </span>
          <div className="flex flex-wrap gap-1.5" role="group" aria-label="Filtrar por quadrimestre de oferta">
            {QUARTER_OPTIONS.map((option) => {
              const isActive = offeredInQuarter === option.value;
              return (
                <button
                  key={option.label}
                  type="button"
                  onClick={() => setOfferedInQuarter(option.value)}
                  className={`rounded-full border px-3 py-1 text-xs font-medium transition-colors ${
                    isActive
                      ? 'border-notebook-accent bg-notebook-accent text-white'
                      : 'border-notebook-rule bg-notebook-paper/70 text-notebook-ink hover:bg-white'
                  }`}
                >
                  {option.label}
                </button>
              );
            })}
          </div>
        </div>
      </div>

      {isLoading && (
        <div className="flex items-center justify-center gap-2 py-12 text-sm text-notebook-graphite">
          <Loader2 className="h-5 w-5 animate-spin text-notebook-accent" aria-hidden="true" />
          <span>Carregando disciplinas do catálogo...</span>
        </div>
      )}

      {isError && (
        <div className="flex items-center gap-3 rounded-xl border border-red-200 bg-red-50 p-4 text-sm text-red-700">
          <AlertCircle className="h-5 w-5 shrink-0" aria-hidden="true" />
          <span>Não foi possível carregar o catálogo curricular. Tente novamente em instantes.</span>
        </div>
      )}

      {!isLoading && !isError && courses && courses.length === 0 && (
        <div className="rounded-xl border border-dashed border-notebook-rule bg-white/60 p-8 text-center">
          <BookOpen className="mx-auto h-8 w-8 text-notebook-graphite/70" aria-hidden="true" />
          <p className="mt-2 text-sm font-medium text-notebook-ink">
            Nenhuma disciplina encontrada
          </p>
          <p className="mt-1 text-xs text-notebook-graphite">
            Ajuste os filtros de busca, categoria ou quadrimestre para visualizar outras opções.
          </p>
        </div>
      )}

      {!isLoading && !isError && courses && courses.length > 0 && (
        <div className="space-y-3">
          <p className="text-xs font-medium text-notebook-graphite">
            {courses.length === 1
              ? '1 disciplina encontrada'
              : `${courses.length} disciplinas encontradas`}
          </p>

          <div className="grid gap-4 sm:grid-cols-2 lg:grid-cols-3">
            {courses.map((course) => (
              <CatalogCourseCard
                key={course.id}
                course={course}
                onSelect={setSelectedCourse}
              />
            ))}
          </div>
        </div>
      )}

      {selectedCourse && (
        <div
          className="fixed inset-0 z-50 flex items-center justify-center p-4"
          role="dialog"
          aria-modal="true"
          aria-labelledby="catalog-course-detail-title"
        >
          <div
            className="fixed inset-0 bg-slate-900/45 backdrop-blur-[1px]"
            onClick={() => setSelectedCourse(null)}
            aria-hidden="true"
          />

          <div className="relative z-10 max-h-[85vh] w-full max-w-2xl overflow-y-auto rounded-2xl border border-notebook-rule bg-notebook-paper p-6 shadow-2xl">
            <div className="flex items-start justify-between gap-4 border-b border-notebook-rule pb-4">
              <div className="space-y-2">
                <div className="flex flex-wrap items-center gap-2">
                  <span className="inline-flex items-center gap-1 rounded-md border border-notebook-rule bg-white px-2.5 py-0.5 font-mono text-xs font-semibold text-notebook-accent">
                    <Hash className="h-3.5 w-3.5" aria-hidden="true" />
                    {selectedCourse.code}
                  </span>
                  {selectedCourse.renderCategoryBadge()}
                </div>
                <h2
                  id="catalog-course-detail-title"
                  className="text-xl font-bold text-notebook-ink"
                >
                  {selectedCourse.name}
                </h2>
              </div>

              <button
                type="button"
                onClick={() => setSelectedCourse(null)}
                aria-label="Fechar detalhes da disciplina"
                className="inline-flex h-8 w-8 shrink-0 items-center justify-center rounded-lg text-notebook-graphite hover:bg-slate-200/70"
              >
                <X className="h-5 w-5" aria-hidden="true" />
              </button>
            </div>

            <div className="mt-4 grid gap-3 sm:grid-cols-3">
              <div className="rounded-lg border border-notebook-rule bg-white/80 p-3">
                <span className="flex items-center gap-1.5 text-xs text-notebook-graphite">
                  <Clock className="h-3.5 w-3.5 text-notebook-accent" aria-hidden="true" />
                  Créditos T-P-E-I
                </span>
                <p className="mt-1 font-mono text-sm font-semibold text-notebook-ink">
                  {selectedCourse.tpeiLabel()}
                </p>
              </div>

              <div className="rounded-lg border border-notebook-rule bg-white/80 p-3">
                <span className="flex items-center gap-1.5 text-xs text-notebook-graphite">
                  <BookOpen className="h-3.5 w-3.5 text-notebook-accent" aria-hidden="true" />
                  Créditos CP
                </span>
                <p className="mt-1 text-sm font-semibold text-notebook-ink">
                  {selectedCourse.cpCredits()} créditos
                </p>
              </div>

              <div className="rounded-lg border border-notebook-rule bg-white/80 p-3">
                <span className="flex items-center gap-1.5 text-xs text-notebook-graphite">
                  <Calendar className="h-3.5 w-3.5 text-notebook-accent" aria-hidden="true" />
                  Oferta Regular
                </span>
                <div className="mt-1">{selectedCourse.renderOfferBadges()}</div>
              </div>
            </div>

            <div className="mt-5 space-y-4">
              <div className="rounded-xl border border-notebook-rule bg-white/85 p-4">
                <h3 className="flex items-center gap-2 text-sm font-semibold text-notebook-ink">
                  <FileText className="h-4 w-4 text-notebook-accent" aria-hidden="true" />
                  Ementa
                </h3>
                <p className="mt-2 whitespace-pre-line text-sm leading-relaxed text-notebook-ink/90">
                  {selectedCourse.syllabus || 'Ementa não informada.'}
                </p>
              </div>

              <div className="rounded-xl border border-notebook-rule bg-white/85 p-4">
                <h3 className="flex items-center gap-2 text-sm font-semibold text-notebook-ink">
                  <Layers className="h-4 w-4 text-notebook-accent" aria-hidden="true" />
                  Classificações por Curso
                </h3>
                <p className="mt-2 whitespace-pre-line text-sm leading-relaxed text-notebook-ink/90">
                  {selectedCourse.courseClassifications || 'Sem classificações adicionais.'}
                </p>
              </div>
            </div>
          </div>
        </div>
      )}
    </section>
  );
}
