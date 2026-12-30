import { useMemo } from 'react';
import { Link } from '@tanstack/react-router';
import {
  AlertCircle,
  Award,
  BookOpen,
  CalendarDays,
  ClipboardEdit,
  GraduationCap,
  History,
  Layers,
  Loader2,
  RefreshCw,
  TrendingUp,
} from 'lucide-react';
import { useDegreePlan, useDegreeSummary } from '../queries/useDegreePlan';
import type { PlannedCourse } from '../../entities/PlannedCourse';

export function DegreeMatrixPage() {
  const {
    data: plan,
    isLoading: isPlanLoading,
    isError: isPlanError,
    refetch: refetchPlan,
  } = useDegreePlan();
  const {
    data: summary,
    isLoading: isSummaryLoading,
    isError: isSummaryError,
    refetch: refetchSummary,
  } = useDegreeSummary();

  const groupedByQuarter = useMemo(() => {
    if (!plan) return [];
    const map = new Map<string, PlannedCourse[]>();
    for (const course of plan.courses) {
      const key = course.quarter || 'Sem quadrimestre';
      const existing = map.get(key) ?? [];
      existing.push(course);
      map.set(key, existing);
    }
    return Array.from(map.entries()).sort(([a], [b]) => a.localeCompare(b));
  }, [plan]);

  if (isPlanLoading || isSummaryLoading) {
    return (
      <section className="flex items-center justify-center py-16 text-notebook-graphite">
        <Loader2 className="mr-2 h-5 w-5 animate-spin text-notebook-accent" aria-hidden="true" />
        <span>Carregando matriz curricular e progresso...</span>
      </section>
    );
  }

  if (isPlanError || isSummaryError) {
    return (
      <section className="rounded-xl border border-red-200 bg-white/90 p-6 text-notebook-ink shadow-xs">
        <div className="flex items-center gap-2 text-red-600">
          <AlertCircle className="h-5 w-5" aria-hidden="true" />
          <h1 className="text-xl font-bold">Erro ao conectar ao servidor</h1>
        </div>
        <p className="mt-2 text-sm text-notebook-graphite">
          Não foi possível carregar sua matriz curricular porque o serviço de planejamento acadêmico está indisponível ou recusou a conexão.
        </p>
        <button
          type="button"
          onClick={() => {
            void refetchPlan();
            void refetchSummary();
          }}
          className="mt-4 inline-flex items-center gap-2 rounded-lg bg-notebook-accent px-4 py-2 text-sm font-semibold text-white transition hover:opacity-90"
        >
          <RefreshCw className="h-4 w-4" aria-hidden="true" />
          Tentar novamente
        </button>
      </section>
    );
  }

  if (!plan) {
    return (
      <section className="rounded-xl border border-amber-300 bg-amber-50/80 p-6 text-notebook-ink">
        <h1 className="text-xl font-bold">Plano de Formação não encontrado</h1>
        <p className="mt-2 text-sm text-notebook-graphite">
          Configure seu curso no onboarding para acompanhar sua matriz curricular e seus índices acadêmicos.
        </p>
        <Link
          to="/onboarding"
          className="mt-4 inline-flex items-center gap-2 rounded-lg bg-notebook-accent px-4 py-2 text-sm font-semibold text-white transition hover:opacity-90"
        >
          <GraduationCap className="h-4 w-4" aria-hidden="true" />
          Ir para Onboarding
        </Link>
      </section>
    );
  }

  const bctCredits = summary?.bctCredits ?? 0;
  const bctTarget = summary?.bctTarget ?? 108;
  const bctPct = summary?.bctPercentage() ?? 0;

  const aeroCredits = summary?.aeroCredits ?? 0;
  const aeroTarget = summary?.aeroTarget ?? 202;
  const aeroPct = summary?.aeroPercentage() ?? 0;

  const totalCredits = summary?.totalCredits ?? 0;
  const totalTarget = summary?.totalTarget ?? 310;
  const totalPct = summary?.totalPercentage() ?? 0;

  return (
    <section className="space-y-6">
      <header className="flex flex-col gap-4 border-b border-notebook-line pb-4 sm:flex-row sm:items-center sm:justify-between">
        <div>
          <div className="flex items-center gap-2.5">
            <GraduationCap className="h-6 w-6 text-notebook-accent" aria-hidden="true" />
            <h1 className="text-2xl font-bold text-notebook-ink">
              Matriz e Progresso
            </h1>
          </div>
          <p className="mt-1 text-sm text-notebook-graphite">
            {plan.getInterdisciplinaryLabel()} + {plan.specificDegree || 'Curso Específico'} · Quadrimestre atual:{' '}
            <span className="font-semibold text-notebook-ink">{plan.currentQuarter}</span>
          </p>
        </div>

        <div className="flex flex-wrap items-center gap-2.5">
          <Link
            to="/planning/grade"
            className="inline-flex items-center gap-2 rounded-lg bg-notebook-accent px-4 py-2 text-sm font-semibold text-white shadow-sm transition hover:opacity-90"
          >
            <ClipboardEdit className="h-4 w-4" aria-hidden="true" />
            Lançar Nota
          </Link>
          <Link
            to="/planning/history"
            className="inline-flex items-center gap-2 rounded-lg border border-notebook-line bg-white/80 px-4 py-2 text-sm font-semibold text-notebook-ink shadow-sm transition hover:bg-white"
          >
            <History className="h-4 w-4 text-notebook-accent" aria-hidden="true" />
            Histórico de Ajustes
          </Link>
        </div>
      </header>

      {/* Cards de Índices Acadêmicos (CR, CA, CP) */}
      <div className="grid grid-cols-1 gap-4 sm:grid-cols-3">
        <article className="rounded-xl border border-notebook-line bg-white/85 p-4 shadow-sm">
          <div className="flex items-center justify-between">
            <span className="text-xs font-semibold uppercase tracking-wide text-notebook-graphite">
              CR · Coeficiente de Rendimento
            </span>
            <Award className="h-5 w-5 text-notebook-accent" aria-hidden="true" />
          </div>
          <p className="mt-2 text-3xl font-bold text-notebook-ink">
            {summary ? summary.formatCr() : '0.00'}
          </p>
        </article>

        <article className="rounded-xl border border-notebook-line bg-white/85 p-4 shadow-sm">
          <div className="flex items-center justify-between">
            <span className="text-xs font-semibold uppercase tracking-wide text-notebook-graphite">
              CA · Coeficiente Acadêmico
            </span>
            <TrendingUp className="h-5 w-5 text-emerald-600" aria-hidden="true" />
          </div>
          <p className="mt-2 text-3xl font-bold text-notebook-ink">
            {summary ? summary.formatCa() : '0.00'}
          </p>
        </article>

        <article className="rounded-xl border border-notebook-line bg-white/85 p-4 shadow-sm">
          <div className="flex items-center justify-between">
            <span className="text-xs font-semibold uppercase tracking-wide text-notebook-graphite">
              CP · Coeficiente de Progressão
            </span>
            <Layers className="h-5 w-5 text-sky-600" aria-hidden="true" />
          </div>
          <p className="mt-2 text-3xl font-bold text-notebook-ink">
            {summary ? summary.formatCp() : '0.000'}
          </p>
        </article>
      </div>

      {/* Barras de Progresso */}
      <div className="rounded-xl border border-notebook-line bg-white/85 p-5 shadow-sm">
        <h2 className="text-base font-bold text-notebook-ink">
          Integralização de Créditos
        </h2>
        <div className="mt-4 space-y-4">
          <div>
            <div className="mb-1 flex items-center justify-between text-sm">
              <span className="font-medium text-notebook-ink">
                BC&amp;T ({bctTarget} cr)
              </span>
              <span className="font-semibold text-notebook-graphite">
                {bctCredits} / {bctTarget} cr ({bctPct}%)
              </span>
            </div>
            <div className="h-3 w-full overflow-hidden rounded-full bg-stone-200">
              <div
                className="h-full rounded-full bg-sky-600 transition-all"
                style={{ width: `${bctPct}%` }}
              />
            </div>
          </div>

          <div>
            <div className="mb-1 flex items-center justify-between text-sm">
              <span className="font-medium text-notebook-ink">
                Eng. Aeroespacial ({aeroTarget} cr)
              </span>
              <span className="font-semibold text-notebook-graphite">
                {aeroCredits} / {aeroTarget} cr ({aeroPct}%)
              </span>
            </div>
            <div className="h-3 w-full overflow-hidden rounded-full bg-stone-200">
              <div
                className="h-full rounded-full bg-amber-600 transition-all"
                style={{ width: `${aeroPct}%` }}
              />
            </div>
          </div>

          <div>
            <div className="mb-1 flex items-center justify-between text-sm">
              <span className="font-medium text-notebook-ink">
                Total ({totalTarget} cr)
              </span>
              <span className="font-semibold text-notebook-graphite">
                {totalCredits} / {totalTarget} cr ({totalPct}%)
              </span>
            </div>
            <div className="h-3 w-full overflow-hidden rounded-full bg-stone-200">
              <div
                className="h-full rounded-full bg-emerald-600 transition-all"
                style={{ width: `${totalPct}%` }}
              />
            </div>
          </div>
        </div>
      </div>

      {/* Matriz Agrupada por Quadrimestre */}
      <div className="space-y-4">
        <div className="flex items-center gap-2">
          <CalendarDays className="h-5 w-5 text-notebook-accent" aria-hidden="true" />
          <h2 className="text-lg font-bold text-notebook-ink">
            Matriz por Quadrimestre
          </h2>
        </div>

        {groupedByQuarter.length === 0 ? (
          <div className="rounded-xl border border-dashed border-notebook-line bg-white/70 p-8 text-center text-sm text-notebook-graphite">
            Nenhuma disciplina cadastrada no plano ainda.
          </div>
        ) : (
          <div className="space-y-5">
            {groupedByQuarter.map(([quarter, courses]) => (
              <div
                key={quarter}
                className="rounded-xl border border-notebook-line bg-white/80 p-4 shadow-sm"
              >
                <div className="mb-3 flex items-center justify-between border-b border-notebook-line/70 pb-2">
                  <h3 className="text-base font-bold text-notebook-ink">
                    {quarter}
                    {quarter === plan.currentQuarter && (
                      <span className="ml-2 rounded-full bg-notebook-accent/15 px-2.5 py-0.5 text-xs font-semibold text-notebook-accent">
                        Atual
                      </span>
                    )}
                  </h3>
                  <span className="text-xs font-medium text-notebook-graphite">
                    {courses.length} {courses.length === 1 ? 'disciplina' : 'disciplinas'}
                  </span>
                </div>

                <div className="grid grid-cols-1 gap-3 md:grid-cols-2 lg:grid-cols-3">
                  {courses.map((course) => (
                    <article
                      key={course.id}
                      className="flex flex-col justify-between rounded-lg border border-notebook-line/80 bg-[#FDF8EC] p-3.5 shadow-xs"
                    >
                      <div>
                        <div className="flex items-start justify-between gap-2">
                          <span className="inline-flex items-center gap-1 text-xs font-bold uppercase tracking-wide text-notebook-accent">
                            <BookOpen className="h-3.5 w-3.5" aria-hidden="true" />
                            {course.courseCode}
                          </span>
                          {course.renderStatusBadge()}
                        </div>
                        <h4 className="mt-1.5 text-sm font-semibold text-notebook-ink">
                          {course.courseName}
                        </h4>
                      </div>

                      <div className="mt-3 flex items-center justify-between border-t border-notebook-line/60 pt-2 text-xs text-notebook-graphite">
                        <span>
                          T-P-E-I: {course.credits.theory}-{course.credits.practice}-
                          {course.credits.extension}-{course.credits.individual}
                        </span>
                        <span className="font-semibold text-notebook-ink">
                          {course.credits.cpCredits} cr
                        </span>
                      </div>
                    </article>
                  ))}
                </div>
              </div>
            ))}
          </div>
        )}
      </div>
    </section>
  );
}
