import { useEffect } from 'react';
import { Link, useNavigate } from '@tanstack/react-router';
import {
  AlertCircle,
  ArrowRight,
  BookOpen,
  FileUp,
  Loader2,
  NotebookPen,
  Plus,
  RefreshCw,
} from 'lucide-react';
import { useDegreePlan } from '../queries/useDegreePlan';
import { useCuratedCourses } from '@modules/course-curation/ui/queries/useCuratedCourses';
import { useCoursePreparationStatus } from '@modules/study-notebook/ui/queries/useCoursePreparation';
import { PlannedCourse } from '../../entities/PlannedCourse';

function CourseQuarterCard({ course }: { course: PlannedCourse }) {
  const { data: prep } = useCoursePreparationStatus(course.courseCode);
  const isReady = prep?.status === 'READY';
  const isPreparing = prep?.status === 'PREPARING';
  const isFailed = prep?.status === 'FAILED';
  const isWaiting = !isReady && !isPreparing && !isFailed;

  return (
    <article className="flex flex-col justify-between gap-4 rounded-2xl border border-notebook-rule bg-white/85 p-5 shadow-xs transition-colors hover:border-notebook-accent">
      <div className="space-y-2.5">
        <div className="flex items-center justify-between gap-2">
          <span className="rounded-md bg-notebook-paper px-2 py-0.5 font-mono text-xs font-semibold text-notebook-graphite">
            {course.courseCode}
          </span>
          {isPreparing ? (
            <span className="inline-flex items-center gap-1 rounded-full border border-sky-300 bg-sky-50 px-2.5 py-0.5 text-xs font-semibold text-sky-800">
              <Loader2 className="h-3 w-3 animate-spin" aria-hidden="true" />
              Preparando {prep.percentage}%
            </span>
          ) : isFailed ? (
            <span className="inline-flex items-center gap-1 rounded-full border border-red-300 bg-red-50 px-2.5 py-0.5 text-xs font-semibold text-red-700">
              <AlertCircle className="h-3 w-3" aria-hidden="true" />
              Falha na preparação
            </span>
          ) : isWaiting ? (
            <span className="inline-flex items-center gap-1 rounded-full border border-amber-300 bg-amber-50 px-2.5 py-0.5 text-xs font-semibold text-amber-800">
              <Loader2 className="h-3 w-3 animate-spin" aria-hidden="true" />
              Aguardando IA
            </span>
          ) : (
            course.renderStatusBadge()
          )}
        </div>

        <h2 className="text-base font-bold text-notebook-ink">
          {course.courseName}
        </h2>

        <p className="text-xs text-notebook-graphite">
          Créditos T-P-E-I: {course.credits.theory}-{course.credits.practice}-
          {course.credits.extension}-{course.credits.individual}
          {course.credits.cpCredits > 0 ? ` • ${course.credits.cpCredits} CP` : ''}
        </p>

        {isPreparing && (
          <div className="group relative space-y-1.5 rounded-lg border border-sky-200 bg-sky-50/90 p-2.5 cursor-help">
            <div className="flex items-center justify-between gap-2 text-[11px] font-semibold text-sky-900">
              <span className="truncate">
                {prep.currentStep} ({prep.completedTasks}/{prep.totalTasks})
              </span>
              <span>{prep.percentage}%</span>
            </div>
            <div className="h-1.5 w-full overflow-hidden rounded-full bg-sky-200">
              <div
                className="h-full rounded-full bg-notebook-accent transition-all duration-500"
                style={{ width: `${prep.percentage}%` }}
              />
            </div>

            {prep.steps && prep.steps.length > 0 && (
              <div className="pointer-events-none absolute left-0 top-full z-30 mt-2 hidden w-72 rounded-xl border border-notebook-rule bg-white p-3 shadow-lg group-hover:block">
                <p className="mb-2 text-[11px] font-bold uppercase tracking-wide text-slate-500">
                  Etapas de Preparação ({prep.completedTasks}/{prep.totalTasks})
                </p>
                <ul className="max-h-56 space-y-1.5 overflow-y-auto text-xs">
                  {prep.steps.map((step, idx) => (
                    <li
                      key={`${step.label}-${idx}`}
                      className={`flex items-start gap-2 ${
                        step.status === 'DONE'
                          ? 'text-emerald-700'
                          : step.status === 'IN_PROGRESS'
                            ? 'font-semibold text-sky-800'
                            : 'text-slate-400'
                      }`}
                    >
                      <span className="mt-0.5 shrink-0">
                        {step.status === 'DONE'
                          ? '✓'
                          : step.status === 'IN_PROGRESS'
                            ? '⟳'
                            : '○'}
                      </span>
                      <span className="leading-snug">{step.label}</span>
                    </li>
                  ))}
                </ul>
              </div>
            )}
          </div>
        )}
      </div>

      <div className="border-t border-notebook-rule/70 pt-3">
        {isReady ? (
          <Link
            to="/notebook"
            search={{ course: course.courseCode } as never}
            className="inline-flex items-center gap-1.5 text-sm font-semibold text-notebook-accent hover:underline"
          >
            Abrir caderno
            <ArrowRight className="h-4 w-4" aria-hidden="true" />
          </Link>
        ) : isPreparing ? (
          <span className="inline-flex items-center gap-1.5 text-sm font-semibold text-slate-400 cursor-not-allowed">
            <Loader2 className="h-4 w-4 animate-spin" aria-hidden="true" />
            Aguarde a preparação ({prep.percentage}%)...
          </span>
        ) : isFailed ? (
          <span className="inline-flex items-center gap-1.5 text-sm font-semibold text-red-500 cursor-not-allowed">
            <AlertCircle className="h-4 w-4" aria-hidden="true" />
            Preparação indisponível
          </span>
        ) : (
          <span className="inline-flex items-center gap-1.5 text-sm font-semibold text-slate-400 cursor-not-allowed">
            <Loader2 className="h-4 w-4 animate-spin" aria-hidden="true" />
            Aguardando preparação...
          </span>
        )}
      </div>
    </article>
  );
}

export function HomePage() {
  const navigate = useNavigate();
  const { data: degreePlan, isLoading, isError, refetch } = useDegreePlan();
  const { data: curatedCourses = [] } = useCuratedCourses();

  useEffect(() => {
    if (!isLoading && !isError && degreePlan === null) {
      void navigate({ to: '/onboarding', replace: true });
    }
  }, [degreePlan, isLoading, isError, navigate]);

  if (isLoading) {
    return (
      <div className="flex min-h-[50vh] items-center justify-center">
        <Loader2
          className="h-7 w-7 animate-spin text-notebook-accent"
          aria-hidden="true"
        />
      </div>
    );
  }

  if (isError) {
    return (
      <section className="mx-auto flex max-w-xl flex-col items-center justify-center py-12 text-center">
        <div className="w-full space-y-5 rounded-2xl border border-red-200 bg-white/90 p-8 shadow-xs">
          <div className="mx-auto flex h-14 w-14 items-center justify-center rounded-2xl bg-red-50 text-red-600">
            <AlertCircle className="h-7 w-7" aria-hidden="true" />
          </div>
          <div className="space-y-2">
            <h1 className="text-xl font-bold text-notebook-ink">
              Não foi possível conectar ao servidor
            </h1>
            <p className="text-sm text-notebook-graphite">
              O serviço de planejamento acadêmico está indisponível ou recusou a
              conexão. Verifique se o backend (Gateway) está rodando e tente
              novamente.
            </p>
          </div>
          <button
            type="button"
            onClick={() => void refetch()}
            className="inline-flex items-center justify-center gap-2 rounded-xl bg-notebook-accent px-5 py-2.5 text-sm font-semibold text-white transition-opacity hover:opacity-90"
          >
            <RefreshCw className="h-4 w-4" aria-hidden="true" />
            Tentar novamente
          </button>
        </div>
      </section>
    );
  }

  if (!degreePlan) {
    return null;
  }

  const plannedCourses = degreePlan.currentQuarterCourses();
  const existingCodes = new Set(
    plannedCourses.map((c) => c.courseCode.toUpperCase())
  );
  const extraCurated = curatedCourses
    .filter(
      (c) =>
        c.quarter === degreePlan.currentQuarter &&
        !existingCodes.has(c.courseCode.toUpperCase())
    )
    .map(
      (c) =>
        new PlannedCourse(
          c.id,
          c.courseCode,
          c.courseName,
          c.quarter,
          'PLANNED',
          null,
          { theory: 4, practice: 0, extension: 0, individual: 4, cpCredits: 4 }
        )
    );
  const quarterCourses = [...plannedCourses, ...extraCurated];

  if (quarterCourses.length === 0) {
    return (
      <section className="mx-auto flex max-w-xl flex-col items-center justify-center py-12 text-center">
        <div className="w-full space-y-6 rounded-2xl border border-notebook-rule bg-white/80 p-8 shadow-xs">
          <div className="mx-auto flex h-14 w-14 items-center justify-center rounded-2xl bg-notebook-accent/10 text-notebook-accent">
            <NotebookPen className="h-7 w-7" aria-hidden="true" />
          </div>

          <div className="space-y-2">
            <h1 className="text-2xl font-bold text-notebook-ink">
              Seu caderno de {degreePlan.currentQuarter} ainda está em branco
            </h1>
            <p className="text-sm text-notebook-graphite">
              {degreePlan.getInterdisciplinaryLabel()} •{' '}
              {degreePlan.specificDegree}. Adicione suas matérias do
              quadrimestre ou importe seu histórico do SIGAA para começar.
            </p>
          </div>

          <div className="flex flex-col justify-center gap-3 pt-2 sm:flex-row">
            <Link
              to="/curation/new"
              className="inline-flex items-center justify-center gap-2 rounded-xl bg-notebook-accent px-5 py-3 text-sm font-semibold text-white transition-opacity hover:opacity-90"
            >
              <Plus className="h-4 w-4" aria-hidden="true" />
              Nova Matéria
            </Link>

            <Link
              to="/onboarding"
              className="inline-flex items-center justify-center gap-2 rounded-xl border border-notebook-rule bg-white px-5 py-3 text-sm font-semibold text-notebook-ink transition-colors hover:bg-notebook-paper"
            >
              <FileUp className="h-4 w-4" aria-hidden="true" />
              Importar Histórico SIGAA
            </Link>
          </div>
        </div>
      </section>
    );
  }

  return (
    <section className="space-y-6 pb-8">
      <header className="flex flex-col gap-4 border-b border-notebook-rule pb-4 sm:flex-row sm:items-center sm:justify-between">
        <div className="space-y-1">
          <div className="flex items-center gap-2.5">
            <BookOpen
              className="h-6 w-6 text-notebook-accent"
              aria-hidden="true"
            />
            <h1 className="text-2xl font-bold text-notebook-ink">
              Cadernos de {degreePlan.currentQuarter}
            </h1>
          </div>
          <p className="text-sm text-notebook-graphite">
            {degreePlan.getInterdisciplinaryLabel()} •{' '}
            {degreePlan.specificDegree}
          </p>
        </div>

        <Link
          to="/curation/new"
          className="inline-flex items-center justify-center gap-2 rounded-xl bg-notebook-accent px-4 py-2.5 text-sm font-semibold text-white transition-opacity hover:opacity-90"
        >
          <Plus className="h-4 w-4" aria-hidden="true" />
          Nova Matéria
        </Link>
      </header>

      <div className="grid gap-4 sm:grid-cols-2 lg:grid-cols-3">
        {quarterCourses.map((course) => (
          <CourseQuarterCard
            key={course.id || course.courseCode}
            course={course}
          />
        ))}
      </div>
    </section>
  );
}
