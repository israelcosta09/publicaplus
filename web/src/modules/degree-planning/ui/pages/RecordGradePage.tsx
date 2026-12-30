import { useEffect, useState, type FormEvent } from 'react';
import { Link } from '@tanstack/react-router';
import {
  AlertTriangle,
  ArrowLeft,
  Ban,
  CheckCircle2,
  ClipboardEdit,
  History,
  Loader2,
  XCircle,
} from 'lucide-react';
import {
  useDegreePlan,
  useRecordCourseStatus,
} from '../queries/useDegreePlan';
import type { CourseGrade } from '../../gateways/degreePlanningGateway';
import type { PlannedCourseStatus } from '../../entities/PlannedCourse';

const GRADES: CourseGrade[] = ['A', 'B', 'C', 'D', 'F', 'O'];

const STATUS_OPTIONS: Array<{
  value: PlannedCourseStatus;
  label: string;
  description: string;
}> = [
  {
    value: 'COMPLETED',
    label: 'Concluída',
    description: 'Disciplina aprovada com conceito final.',
  },
  {
    value: 'FAILED',
    label: 'Reprovada',
    description: 'Dispara realocação automática na matriz.',
  },
  {
    value: 'CANCELLED',
    label: 'Trancada',
    description: 'Disciplina cancelada/trancada com realocação.',
  },
];

export function RecordGradePage() {
  const { data: plan, isLoading } = useDegreePlan();
  const recordMutation = useRecordCourseStatus();

  const [selectedCourseId, setSelectedCourseId] = useState<string>('');
  const [status, setStatus] = useState<PlannedCourseStatus>('COMPLETED');
  const [grade, setGrade] = useState<CourseGrade | undefined>('A');
  const [feedbackMessage, setFeedbackMessage] = useState<string | null>(null);

  useEffect(() => {
    if (plan && plan.courses.length > 0 && !selectedCourseId) {
      setSelectedCourseId(plan.courses[0].id);
    }
  }, [plan, selectedCourseId]);

  const selectedCourse = plan?.courses.find((c) => c.id === selectedCourseId) ?? null;
  const triggersReallocation = status === 'FAILED' || status === 'CANCELLED';

  function handleSelectStatus(nextStatus: PlannedCourseStatus) {
    setStatus(nextStatus);
    setFeedbackMessage(null);
    if (nextStatus === 'CANCELLED') {
      setGrade(undefined);
    } else if (nextStatus === 'FAILED') {
      setGrade('F');
    } else if (!grade || grade === 'F' || grade === 'O') {
      setGrade('A');
    }
  }

  async function handleSubmit(event: FormEvent) {
    event.preventDefault();
    if (!selectedCourseId) return;

    setFeedbackMessage(null);
    try {
      await recordMutation.mutateAsync({
        courseId: selectedCourseId,
        status,
        grade: status === 'CANCELLED' ? undefined : grade,
      });
      setFeedbackMessage(
        triggersReallocation
          ? 'Situação registrada e realocação automática aplicada com sucesso.'
          : 'Nota lançada com sucesso no seu plano de formação.'
      );
    } catch {
      // Erro tratado via recordMutation.isError
    }
  }

  if (isLoading) {
    return (
      <section className="flex items-center justify-center py-16 text-notebook-graphite">
        <Loader2 className="mr-2 h-5 w-5 animate-spin text-notebook-accent" aria-hidden="true" />
        <span>Carregando disciplinas do plano...</span>
      </section>
    );
  }

  return (
    <section className="mx-auto max-w-3xl space-y-6">
      <header className="flex flex-col gap-3 border-b border-notebook-line pb-4 sm:flex-row sm:items-center sm:justify-between">
        <div>
          <div className="flex items-center gap-2.5">
            <ClipboardEdit className="h-6 w-6 text-notebook-accent" aria-hidden="true" />
            <h1 className="text-2xl font-bold text-notebook-ink">
              Lançar Nota e Realocação
            </h1>
          </div>
          <p className="mt-1 text-sm text-notebook-graphite">
            Registre o resultado de uma disciplina e visualize o impacto automático na sua matriz.
          </p>
        </div>

        <div className="flex items-center gap-2">
          <Link
            to="/planning"
            className="inline-flex items-center gap-1.5 rounded-lg border border-notebook-line bg-white/80 px-3 py-2 text-sm font-semibold text-notebook-ink transition hover:bg-white"
          >
            <ArrowLeft className="h-4 w-4" aria-hidden="true" />
            Matriz
          </Link>
          <Link
            to="/planning/history"
            className="inline-flex items-center gap-1.5 rounded-lg border border-notebook-line bg-white/80 px-3 py-2 text-sm font-semibold text-notebook-ink transition hover:bg-white"
          >
            <History className="h-4 w-4 text-notebook-accent" aria-hidden="true" />
            Histórico
          </Link>
        </div>
      </header>

      <form
        onSubmit={handleSubmit}
        className="space-y-6 rounded-xl border border-notebook-line bg-white/85 p-6 shadow-sm"
      >
        {/* Seleção da Disciplina */}
        <div>
          <label
            htmlFor="course-select"
            className="block text-sm font-semibold text-notebook-ink"
          >
            Disciplina do Plano
          </label>
          <select
            id="course-select"
            value={selectedCourseId}
            onChange={(e) => {
              setSelectedCourseId(e.target.value);
              setFeedbackMessage(null);
            }}
            className="mt-1.5 w-full rounded-lg border border-notebook-line bg-[#FDF8EC] px-3 py-2.5 text-sm text-notebook-ink focus:border-notebook-accent focus:outline-none"
            required
          >
            {!plan || plan.courses.length === 0 ? (
              <option value="">Nenhuma disciplina disponível</option>
            ) : (
              plan.courses.map((course) => (
                <option key={course.id} value={course.id}>
                  {course.courseCode} — {course.courseName} ({course.quarter})
                </option>
              ))
            )}
          </select>
        </div>

        {/* Botões de Situação */}
        <div>
          <span className="block text-sm font-semibold text-notebook-ink">
            Situação da Disciplina
          </span>
          <div className="mt-2 grid grid-cols-1 gap-3 sm:grid-cols-3">
            {STATUS_OPTIONS.map((option) => {
              const isSelected = status === option.value;
              return (
                <button
                  key={option.value}
                  type="button"
                  onClick={() => handleSelectStatus(option.value)}
                  className={`flex flex-col items-start rounded-lg border p-3.5 text-left transition ${
                    isSelected
                      ? 'border-notebook-accent bg-notebook-accent/10 ring-1 ring-notebook-accent'
                      : 'border-notebook-line bg-[#FDF8EC]/60 hover:bg-[#FDF8EC]'
                  }`}
                >
                  <div className="flex items-center gap-2 font-semibold text-notebook-ink">
                    {option.value === 'COMPLETED' && (
                      <CheckCircle2 className="h-4 w-4 text-emerald-600" aria-hidden="true" />
                    )}
                    {option.value === 'FAILED' && (
                      <XCircle className="h-4 w-4 text-red-600" aria-hidden="true" />
                    )}
                    {option.value === 'CANCELLED' && (
                      <Ban className="h-4 w-4 text-stone-600" aria-hidden="true" />
                    )}
                    <span>{option.label}</span>
                  </div>
                  <span className="mt-1 text-xs text-notebook-graphite">
                    {option.description}
                  </span>
                </button>
              );
            })}
          </div>
        </div>

        {/* Botões de Conceito (A - O) */}
        <div>
          <span className="block text-sm font-semibold text-notebook-ink">
            Conceito {status === 'CANCELLED' ? '(não aplicável para Trancada)' : '(A–O)'}
          </span>
          <div className="mt-2 flex flex-wrap gap-2">
            {GRADES.map((g) => {
              const isSelected = grade === g;
              const isDisabled = status === 'CANCELLED';
              return (
                <button
                  key={g}
                  type="button"
                  disabled={isDisabled}
                  onClick={() => setGrade(g)}
                  className={`h-11 w-12 rounded-lg border text-sm font-bold transition ${
                    isDisabled
                      ? 'cursor-not-allowed border-stone-200 bg-stone-100 text-stone-400'
                      : isSelected
                        ? 'border-notebook-accent bg-notebook-accent text-white shadow-xs'
                        : 'border-notebook-line bg-[#FDF8EC] text-notebook-ink hover:border-notebook-accent'
                  }`}
                >
                  {g}
                </button>
              );
            })}
          </div>
        </div>

        {/* Preview da Realocação Automática */}
        {triggersReallocation && selectedCourse && (
          <div className="rounded-xl border border-amber-300 bg-amber-50/90 p-4 text-sm text-amber-950">
            <div className="flex items-start gap-3">
              <AlertTriangle
                className="mt-0.5 h-5 w-5 shrink-0 text-amber-600"
                aria-hidden="true"
              />
              <div className="space-y-1">
                <p className="font-bold">
                  Prévia da Realocação Automática
                </p>
                <p>
                  Ao marcar{' '}
                  <span className="font-semibold">
                    {selectedCourse.courseCode} — {selectedCourse.courseName}
                  </span>{' '}
                  como{' '}
                  <span className="font-semibold">
                    {status === 'FAILED' ? 'Reprovada' : 'Trancada'}
                  </span>
                  , a disciplina (atualmente em{' '}
                  <span className="font-semibold">{selectedCourse.quarter}</span>) será
                  realocada automaticamente para o próximo quadrimestre disponível,
                  ajustando em cascata eventuais pré-requisitos dependentes.
                </p>
                <p className="text-xs text-amber-800">
                  Você poderá reverter este ajuste a qualquer momento no Histórico de Ajustes (LIFO).
                </p>
              </div>
            </div>
          </div>
        )}

        {feedbackMessage && (
          <div className="rounded-lg border border-emerald-300 bg-emerald-50 p-3 text-sm font-medium text-emerald-800">
            {feedbackMessage}
          </div>
        )}

        {recordMutation.isError && (
          <div className="rounded-lg border border-red-300 bg-red-50 p-3 text-sm font-medium text-red-800">
            Não foi possível registrar a situação da disciplina. Tente novamente.
          </div>
        )}

        <div className="flex items-center justify-end gap-3 pt-2">
          <button
            type="submit"
            disabled={!selectedCourseId || recordMutation.isPending}
            className="inline-flex items-center gap-2 rounded-lg bg-notebook-accent px-5 py-2.5 text-sm font-semibold text-white shadow-sm transition hover:opacity-90 disabled:cursor-not-allowed disabled:opacity-50"
          >
            {recordMutation.isPending && (
              <Loader2 className="h-4 w-4 animate-spin" aria-hidden="true" />
            )}
            Confirmar Nota e Realocar
          </button>
        </div>
      </form>
    </section>
  );
}
