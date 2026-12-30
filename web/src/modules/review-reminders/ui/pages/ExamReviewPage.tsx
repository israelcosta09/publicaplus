import { useMemo, useState, type FormEvent } from 'react';
import { useNavigate } from '@tanstack/react-router';
import {
  AlertTriangle,
  ArrowLeft,
  Calendar,
  CheckCircle2,
  ClipboardCheck,
  Flame,
  Plus,
} from 'lucide-react';
import { Button } from '@shared/ui/atoms/Button';
import {
  useCompleteExamReviewSession,
  useCreateExamReviewSession,
  useExamReviewSessions,
  useMindMapNodes,
} from '@modules/review-reminders/ui/queries/useMindMapAndExamReview';

export function ExamReviewPage() {
  const navigate = useNavigate();
  const [courseCode, setCourseCode] = useState('BCN0402');
  const [title, setTitle] = useState('');
  const [examDate, setExamDate] = useState('');
  const [extraConcepts, setExtraConcepts] = useState('');
  const [checkedBySession, setCheckedBySession] = useState<
    Record<string, Record<string, boolean>>
  >({});

  const normalizedCourse = courseCode.trim() || undefined;
  const { data: mindMapNodes = [] } = useMindMapNodes(normalizedCourse);
  const { data: sessions = [], isLoading } =
    useExamReviewSessions(normalizedCourse);
  const createSessionMutation = useCreateExamReviewSession();
  const completeSessionMutation = useCompleteExamReviewSession();

  const prioritizedGapConcepts = useMemo(
    () => mindMapNodes.filter((node) => node.isGap()).map((node) => node.conceptTitle),
    [mindMapNodes]
  );

  function handleCreateSession(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const trimmedCourse = courseCode.trim();
    const trimmedTitle = title.trim();
    if (!trimmedCourse || !trimmedTitle) return;

    const manualConcepts = extraConcepts
      .split(',')
      .map((item) => item.trim())
      .filter(Boolean);

    const uniqueFocusConcepts = Array.from(
      new Set([...prioritizedGapConcepts, ...manualConcepts])
    );

    createSessionMutation.mutate(
      {
        courseCode: trimmedCourse,
        title: trimmedTitle,
        examDate: examDate || null,
        focusConceptsJson: JSON.stringify(uniqueFocusConcepts),
      },
      {
        onSuccess: () => {
          setTitle('');
          setExamDate('');
          setExtraConcepts('');
        },
      }
    );
  }

  function toggleConceptCheck(sessionId: string, concept: string) {
    setCheckedBySession((prev) => {
      const currentSession = prev[sessionId] ?? {};
      return {
        ...prev,
        [sessionId]: {
          ...currentSession,
          [concept]: !currentSession[concept],
        },
      };
    });
  }

  return (
    <section className="space-y-6">
      <header className="flex flex-wrap items-center justify-between gap-4">
        <div className="flex items-center gap-3">
          <div className="flex h-10 w-10 items-center justify-center rounded-xl bg-amber-100 text-amber-800">
            <Flame className="h-5 w-5" aria-hidden="true" />
          </div>
          <div>
            <h1 className="text-2xl font-bold text-notebook-ink">
              Modo Revisão de Prova
            </h1>
            <p className="text-sm text-notebook-graphite">
              Monte sessões de revisão priorizando automaticamente as lacunas do seu
              Mapa Mental.
            </p>
          </div>
        </div>

        <Button
          variant="secondary"
          icon={ArrowLeft}
          onClick={() => void navigate({ to: '/mindmap' as never })}
        >
          Voltar ao Mapa Mental
        </Button>
      </header>

      <form
        onSubmit={handleCreateSession}
        className="space-y-4 rounded-xl border border-notebook-rule bg-white/90 p-5 shadow-sm"
      >
        <div className="flex flex-wrap items-center justify-between gap-2">
          <h2 className="text-base font-semibold text-notebook-ink">
            Nova Sessão de Revisão
          </h2>
          <span className="inline-flex items-center gap-1.5 rounded-full border border-red-200 bg-red-50 px-2.5 py-1 text-xs font-medium text-red-700">
            <AlertTriangle className="h-3.5 w-3.5" aria-hidden="true" />
            {prioritizedGapConcepts.length} lacuna(s) detectada(s) na disciplina
          </span>
        </div>

        <div className="grid gap-4 md:grid-cols-3">
          <div className="space-y-1">
            <label
              htmlFor="exam-review-course"
              className="block text-xs font-medium text-notebook-graphite"
            >
              Disciplina
            </label>
            <input
              id="exam-review-course"
              type="text"
              required
              value={courseCode}
              onChange={(event) => setCourseCode(event.target.value)}
              placeholder="Ex.: BCN0402"
              className="w-full rounded-lg border border-notebook-rule bg-white px-3 py-2 text-sm text-notebook-ink focus:border-notebook-accent focus:outline-none focus:ring-2 focus:ring-notebook-accent/20"
            />
          </div>

          <div className="space-y-1">
            <label
              htmlFor="exam-review-title"
              className="block text-xs font-medium text-notebook-graphite"
            >
              Título da Revisão
            </label>
            <input
              id="exam-review-title"
              type="text"
              required
              value={title}
              onChange={(event) => setTitle(event.target.value)}
              placeholder="Ex.: Revisão P1 — Integrais e Limites"
              className="w-full rounded-lg border border-notebook-rule bg-white px-3 py-2 text-sm text-notebook-ink focus:border-notebook-accent focus:outline-none focus:ring-2 focus:ring-notebook-accent/20"
            />
          </div>

          <div className="space-y-1">
            <label
              htmlFor="exam-review-date"
              className="block text-xs font-medium text-notebook-graphite"
            >
              Data da Prova (opcional)
            </label>
            <input
              id="exam-review-date"
              type="date"
              value={examDate}
              onChange={(event) => setExamDate(event.target.value)}
              className="w-full rounded-lg border border-notebook-rule bg-white px-3 py-2 text-sm text-notebook-ink focus:border-notebook-accent focus:outline-none focus:ring-2 focus:ring-notebook-accent/20"
            />
          </div>
        </div>

        {prioritizedGapConcepts.length > 0 && (
          <div className="rounded-lg border border-red-200 bg-red-50/60 p-3">
            <p className="text-xs font-semibold text-red-800">
              Lacunas incluídas automaticamente na sessão:
            </p>
            <div className="mt-2 flex flex-wrap gap-1.5">
              {prioritizedGapConcepts.map((concept) => (
                <span
                  key={concept}
                  className="rounded-full border border-red-200 bg-white px-2.5 py-0.5 text-xs font-medium text-red-700"
                >
                  {concept}
                </span>
              ))}
            </div>
          </div>
        )}

        <div className="flex flex-wrap items-end justify-between gap-4">
          <div className="min-w-[240px] flex-1 space-y-1">
            <label
              htmlFor="exam-review-extra-concepts"
              className="block text-xs font-medium text-notebook-graphite"
            >
              Conceitos adicionais (separados por vírgula, opcional)
            </label>
            <input
              id="exam-review-extra-concepts"
              type="text"
              value={extraConcepts}
              onChange={(event) => setExtraConcepts(event.target.value)}
              placeholder="Ex.: Regra da Cadeia, Teorema do Valor Médio"
              className="w-full rounded-lg border border-notebook-rule bg-white px-3 py-2 text-sm text-notebook-ink focus:border-notebook-accent focus:outline-none focus:ring-2 focus:ring-notebook-accent/20"
            />
          </div>

          <Button
            type="submit"
            icon={Plus}
            disabled={createSessionMutation.isPending}
          >
            {createSessionMutation.isPending
              ? 'Criando sessão...'
              : 'Criar Sessão de Revisão'}
          </Button>
        </div>
      </form>

      {isLoading ? (
        <p className="text-sm text-notebook-graphite">
          Carregando sessões de revisão...
        </p>
      ) : sessions.length === 0 ? (
        <div className="flex flex-col items-center justify-center rounded-xl border border-dashed border-notebook-rule bg-white/70 px-6 py-12 text-center">
          <div className="flex h-12 w-12 items-center justify-center rounded-full bg-amber-50 text-amber-700">
            <ClipboardCheck className="h-6 w-6" aria-hidden="true" />
          </div>
          <h2 className="mt-3 text-base font-semibold text-notebook-ink">
            Nenhuma sessão de revisão criada
          </h2>
          <p className="mt-1 max-w-md text-sm text-notebook-graphite">
            Crie uma sessão acima para gerar um checklist focado nas lacunas da
            disciplina.
          </p>
        </div>
      ) : (
        <div className="grid gap-4 md:grid-cols-2">
          {sessions.map((session) => {
            const concepts = session.parseFocusConcepts();
            const checkedMap = checkedBySession[session.id] ?? {};
            const checkedCount = concepts.filter((c) => checkedMap[c]).length;
            const progressPercent =
              concepts.length > 0
                ? Math.round((checkedCount / concepts.length) * 100)
                : 0;

            return (
              <article
                key={session.id}
                className="flex flex-col justify-between space-y-4 rounded-xl border border-notebook-rule bg-white/95 p-5 shadow-sm"
              >
                <div className="space-y-3">
                  <div className="flex items-start justify-between gap-3">
                    <div>
                      <span className="text-xs font-semibold uppercase tracking-wide text-notebook-accent">
                        {session.courseCode}
                      </span>
                      <h3 className="text-base font-bold text-notebook-ink">
                        {session.title}
                      </h3>
                    </div>
                    {session.renderStatusBadge()}
                  </div>

                  {session.examDate && (
                    <p className="flex items-center gap-1.5 text-xs text-notebook-graphite">
                      <Calendar className="h-3.5 w-3.5" aria-hidden="true" />
                      <span>Data da prova: {session.examDate}</span>
                    </p>
                  )}

                  <div className="space-y-2">
                    <div className="flex items-center justify-between text-xs text-notebook-graphite">
                      <span className="font-medium">Checklist de Conceitos</span>
                      <span>
                        {checkedCount}/{concepts.length} revisados ({progressPercent}%)
                      </span>
                    </div>

                    <div className="h-1.5 w-full overflow-hidden rounded-full bg-slate-100">
                      <div
                        className="h-full rounded-full bg-notebook-accent transition-all"
                        style={{
                          width: `${session.isCompleted() ? 100 : progressPercent}%`,
                        }}
                      />
                    </div>

                    {concepts.length === 0 ? (
                      <p className="text-xs text-notebook-graphite">
                        Nenhum conceito prioritário listado nesta sessão.
                      </p>
                    ) : (
                      <ul className="space-y-1.5 pt-1">
                        {concepts.map((concept) => {
                          const isChecked =
                            session.isCompleted() || Boolean(checkedMap[concept]);
                          return (
                            <li key={concept}>
                              <label className="flex cursor-pointer items-center gap-2 rounded-md px-2 py-1 text-sm hover:bg-slate-50">
                                <input
                                  type="checkbox"
                                  checked={isChecked}
                                  disabled={session.isCompleted()}
                                  onChange={() =>
                                    toggleConceptCheck(session.id, concept)
                                  }
                                  className="h-4 w-4 rounded border-slate-300 text-notebook-accent focus:ring-notebook-accent"
                                />
                                <span
                                  className={
                                    isChecked
                                      ? 'text-notebook-graphite line-through'
                                      : 'text-notebook-ink'
                                  }
                                >
                                  {concept}
                                </span>
                              </label>
                            </li>
                          );
                        })}
                      </ul>
                    )}
                  </div>
                </div>

                {!session.isCompleted() && (
                  <div className="border-t border-slate-100 pt-3">
                    <Button
                      variant="primary"
                      size="sm"
                      icon={CheckCircle2}
                      disabled={completeSessionMutation.isPending}
                      onClick={() =>
                        completeSessionMutation.mutate({
                          id: session.id,
                          payload: {
                            title: session.title,
                            examDate: session.examDate,
                            focusConceptsJson: session.focusConceptsJson,
                          },
                        })
                      }
                    >
                      Marcar Sessão como Concluída
                    </Button>
                  </div>
                )}
              </article>
            );
          })}
        </div>
      )}
    </section>
  );
}
