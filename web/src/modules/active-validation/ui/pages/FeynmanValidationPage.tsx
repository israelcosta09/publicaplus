import { useEffect, useMemo, useState } from 'react';
import {
  BookOpen,
  Brain,
  ChevronDown,
  ChevronUp,
  FileText,
  HelpCircle,
  History,
  Loader2,
  MessageSquareText,
  Mic,
  MicOff,
  PenTool,
  Send,
  ShieldCheck,
  Sparkles,
  Trash2,
} from 'lucide-react';
import { Button } from '@shared/ui/atoms/Button';
import { Badge } from '@shared/ui/atoms/Badge';
import { FeynmanSessionEntity } from '@modules/active-validation/entities/FeynmanSessionEntity';
import {
  useCreateFeynmanSession,
  useDeleteFeynmanSession,
  useEvaluateFeynmanSession,
  useFeynmanSessions,
} from '@modules/active-validation/ui/queries/useFeynmanSessions';
import { useVoiceTranscription } from '@modules/active-validation/ui/hooks/useVoiceTranscription';
import { useNotebookPages } from '@modules/study-notebook/ui/queries/useNotebookPages';
import { useDegreePlan } from '@modules/degree-planning/ui/queries/useDegreePlan';
import { useCuratedCourses } from '@modules/course-curation/ui/queries/useCuratedCourses';
import { NotebookCanvas } from '@modules/study-notebook/ui/organisms/NotebookCanvas';
import { LatexEditorModal } from '@modules/study-notebook/ui/organisms/LatexEditorModal';

const COURSE_OPTIONS = [
  { code: 'FVV', label: 'FVV — Funções de Várias Variáveis' },
  { code: 'ALGA', label: 'ALGA — Álgebra Linear e Geometria Analítica' },
  { code: 'ED', label: 'ED — Estruturas de Dados' },
  { code: 'CALC1', label: 'CALC1 — Cálculo I' },
  { code: 'FIS1', label: 'FIS1 — Física I' },
] as const;

const SUGGESTED_CONCEPTS: Record<string, string[]> = {
  FVV: ['Gradiente e Derivada Direcional', 'Teorema de Green', 'Integrais Múltiplas'],
  ALGA: ['Autovalores e Autovetores', 'Transformações Lineares', 'Espaços Vetoriais'],
  ED: ['Árvores Rubro-Negras', 'Grafos e Busca em Largura', 'Tabelas Hash'],
  CALC1: ['Teorema Fundamental do Cálculo', 'Regra da Cadeia', 'Limites e Continuidade'],
  FIS1: ['Leis de Newton', 'Conservação de Energia Mecânica', 'Momento Linear'],
};

export function FeynmanValidationPage() {
  const { data: degreePlan } = useDegreePlan();
  const { data: curatedCourses = [] } = useCuratedCourses();

  const dynamicCourseOptions = useMemo(() => {
    const planned = degreePlan?.currentQuarterCourses() ?? [];
    const currentQuarter = degreePlan?.currentQuarter;
    const merged = new Map<string, { code: string; label: string }>();

    for (const c of planned) {
      merged.set(c.courseCode.toUpperCase(), {
        code: c.courseCode,
        label: `${c.courseCode} — ${c.courseName}`,
      });
    }
    for (const c of curatedCourses) {
      if (!currentQuarter || c.quarter === currentQuarter) {
        if (!merged.has(c.courseCode.toUpperCase())) {
          merged.set(c.courseCode.toUpperCase(), {
            code: c.courseCode,
            label: `${c.courseCode} — ${c.courseName}`,
          });
        }
      }
    }

    if (merged.size === 0) {
      return COURSE_OPTIONS.map((c) => ({ code: c.code as string, label: c.label as string }));
    }
    return Array.from(merged.values());
  }, [degreePlan, curatedCourses]);

  const [courseCode, setCourseCode] = useState<string>('FVV');

  useEffect(() => {
    if (
      dynamicCourseOptions.length > 0 &&
      !dynamicCourseOptions.some((o) => o.code === courseCode)
    ) {
      setCourseCode(dynamicCourseOptions[0].code);
    }
  }, [dynamicCourseOptions, courseCode]);
  const [conceptTitle, setConceptTitle] = useState<string>('');
  const [explanation, setExplanation] = useState<string>('');
  const [withConsultation, setWithConsultation] = useState<boolean>(false);
  const [isCanvasExpanded, setIsCanvasExpanded] = useState<boolean>(true);
  const [historyFilterCourse, setHistoryFilterCourse] = useState<string>('');
  const [selectedSession, setSelectedSession] = useState<FeynmanSessionEntity | null>(
    null
  );
  const [formError, setFormError] = useState<string | null>(null);
  const [isLatexModalOpen, setIsLatexModalOpen] = useState(false);

  const {
    data: notebookPages = [],
    isLoading: isLoadingNotebookPages,
    isError: isNotebookPagesError,
  } = useNotebookPages(courseCode);

  const {
    data: sessions = [],
    isLoading: isLoadingSessions,
    isError: isSessionsError,
  } = useFeynmanSessions(historyFilterCourse || undefined);

  const createSession = useCreateFeynmanSession();
  const evaluateSession = useEvaluateFeynmanSession();
  const deleteSession = useDeleteFeynmanSession();

  const voice = useVoiceTranscription();

  useEffect(() => {
    if (voice.transcript) {
      setExplanation(voice.transcript);
    }
  }, [voice.transcript]);

  const isSubmitting = createSession.isPending || evaluateSession.isPending;

  async function handleSubmit(event: React.FormEvent) {
    event.preventDefault();
    setFormError(null);

    const trimmedConcept = conceptTitle.trim();
    const trimmedExplanation = explanation.trim();

    if (!trimmedConcept) {
      setFormError('Informe o conceito que você deseja explicar.');
      return;
    }
    if (trimmedExplanation.length < 20) {
      setFormError(
        'Escreva uma explicação mais detalhada (mínimo de 20 caracteres) para receber um diagnóstico preciso.'
      );
      return;
    }

    if (voice.isRecording) {
      voice.stop();
    }

    try {
      const created = await createSession.mutateAsync({
        courseCode,
        conceptTitle: trimmedConcept,
        studentExplanation: trimmedExplanation,
      });

      const evaluated = await evaluateSession.mutateAsync({
        id: created.id,
        studentExplanation: trimmedExplanation,
        withConsultation,
      });
      setSelectedSession(evaluated);
      setConceptTitle('');
      setExplanation('');
      voice.clear();
    } catch {
      setFormError(
        'Não foi possível concluir a avaliação agora. Tente novamente em instantes.'
      );
    }
  }

  async function handleEvaluateExisting(session: FeynmanSessionEntity) {
    setFormError(null);
    try {
      const evaluated = await evaluateSession.mutateAsync({
        id: session.id,
        studentExplanation: session.studentExplanation,
        withConsultation,
      });
      setSelectedSession(evaluated);
    } catch {
      setFormError('Erro ao avaliar esta sessão. Tente novamente.');
    }
  }

  async function handleDelete(id: string) {
    try {
      await deleteSession.mutateAsync(id);
      if (selectedSession?.id === id) {
        setSelectedSession(null);
      }
    } catch {
      setFormError('Não foi possível excluir a sessão.');
    }
  }

  const conceptSuggestions = useMemo(() => {
    const matchingCurated = curatedCourses
      .filter((c) => c.courseCode.toUpperCase() === courseCode.toUpperCase())
      .at(-1);
    if (matchingCurated && matchingCurated.concepts.length > 0) {
      return [...matchingCurated.concepts]
        .sort((a, b) => a.orderIndex - b.orderIndex)
        .map((c) => c.title)
        .filter(Boolean);
    }
    return SUGGESTED_CONCEPTS[courseCode] ?? [];
  }, [curatedCourses, courseCode]);

  return (
    <div className="mx-auto max-w-6xl space-y-6 pb-10">
      {/* Page Header */}
      <header className="flex flex-col gap-2 border-b border-notebook-rule pb-4 sm:flex-row sm:items-center sm:justify-between">
        <div>
          <div className="flex items-center gap-2">
            <Brain className="h-6 w-6 text-notebook-accent" aria-hidden="true" />
            <h1 className="text-2xl font-bold text-notebook-ink">
              Validação Ativa — Método Feynman
            </h1>
          </div>
          <p className="mt-1 text-sm text-slate-600">
            Ensine um conceito com suas próprias palavras para identificar lacunas de
            compreensão e consolidar o aprendizado.
          </p>
        </div>
        <Badge variant="blue" icon={Sparkles}>
          Diagnóstico Inteligente
        </Badge>
      </header>

      <div className="grid grid-cols-1 gap-6 lg:grid-cols-12">
        {/* Left Column: Explanation Form */}
        <section className="space-y-4 lg:col-span-7">
          <form
            onSubmit={handleSubmit}
            className="rounded-xl border border-notebook-rule bg-white/90 p-5 shadow-sm"
          >
            <h2 className="mb-4 flex items-center gap-2 text-lg font-semibold text-notebook-ink">
              <MessageSquareText
                className="h-5 w-5 text-notebook-accent"
                aria-hidden="true"
              />
              Nova Explicação
            </h2>

            <div className="space-y-4">
              {/* Consultation Mode Switch */}
              <div className="rounded-lg border border-slate-200 bg-slate-50/70 p-3">
                <div className="flex flex-wrap items-center justify-between gap-2">
                  <span className="text-sm font-medium text-notebook-ink">
                    Modo de Validação
                  </span>
                  <div
                    role="group"
                    aria-label="Modo de consulta"
                    className="inline-flex rounded-lg border border-slate-300 bg-white p-0.5 shadow-xs"
                  >
                    <button
                      type="button"
                      aria-pressed={!withConsultation}
                      onClick={() => setWithConsultation(false)}
                      className={`rounded-md px-3 py-1.5 text-xs font-semibold transition-colors ${
                        !withConsultation
                          ? 'bg-notebook-accent text-white shadow-xs'
                          : 'text-slate-600 hover:bg-slate-100 hover:text-notebook-ink'
                      }`}
                    >
                      Sem consulta
                    </button>
                    <button
                      type="button"
                      aria-pressed={withConsultation}
                      onClick={() => setWithConsultation(true)}
                      className={`rounded-md px-3 py-1.5 text-xs font-semibold transition-colors ${
                        withConsultation
                          ? 'bg-amber-600 text-white shadow-xs'
                          : 'text-slate-600 hover:bg-slate-100 hover:text-notebook-ink'
                      }`}
                    >
                      Com consulta
                    </button>
                  </div>
                </div>

                <div className="mt-2 flex items-center gap-2">
                  {withConsultation ? (
                    <Badge variant="yellow" icon={BookOpen}>
                      Consulta às anotações liberada · Teto máximo: Em Evolução
                    </Badge>
                  ) : (
                    <Badge variant="green" icon={ShieldCheck}>
                      Teto: Dominado
                    </Badge>
                  )}
                </div>
              </div>

              {/* Course Selection */}
              <div>
                <label
                  htmlFor="feynman-course"
                  className="mb-1.5 block text-sm font-medium text-notebook-ink"
                >
                  Disciplina
                </label>
                <select
                  id="feynman-course"
                  value={courseCode}
                  onChange={(e) => setCourseCode(e.target.value)}
                  className="w-full rounded-lg border border-slate-300 bg-white px-3 py-2 text-sm text-notebook-ink focus:border-notebook-accent focus:outline-none focus:ring-2 focus:ring-notebook-accent/30"
                >
                  {dynamicCourseOptions.map((course) => (
                    <option key={course.code} value={course.code}>
                      {course.label}
                    </option>
                  ))}
                </select>
              </div>

              {/* Concept Input */}
              <div>
                <label
                  htmlFor="feynman-concept"
                  className="mb-1.5 block text-sm font-medium text-notebook-ink"
                >
                  Conceito
                </label>
                <input
                  id="feynman-concept"
                  type="text"
                  value={conceptTitle}
                  onChange={(e) => setConceptTitle(e.target.value)}
                  placeholder="Ex.: Gradiente e Derivada Direcional"
                  className="w-full rounded-lg border border-slate-300 bg-white px-3 py-2 text-sm text-notebook-ink placeholder:text-slate-400 focus:border-notebook-accent focus:outline-none focus:ring-2 focus:ring-notebook-accent/30"
                />
                {conceptSuggestions.length > 0 && (
                  <div className="mt-2 flex flex-wrap gap-1.5">
                    {conceptSuggestions.map((suggestion) => (
                      <button
                        key={suggestion}
                        type="button"
                        onClick={() => setConceptTitle(suggestion)}
                        className="rounded-full border border-slate-200 bg-slate-50 px-2.5 py-0.5 text-xs text-slate-600 transition-colors hover:border-notebook-accent/50 hover:bg-blue-50 hover:text-notebook-accent"
                      >
                        {suggestion}
                      </button>
                    ))}
                  </div>
                )}
              </div>

              {/* Explanation Textarea + Voice Capture */}
              <div>
                <div className="mb-1.5 flex items-center justify-between gap-2">
                  <label
                    htmlFor="feynman-explanation"
                    className="block text-sm font-medium text-notebook-ink"
                  >
                    Explique como se estivesse ensinando a um colega
                  </label>
                  {voice.isSupported && (
                    <Button
                      type="button"
                      variant={voice.isRecording ? 'danger' : 'secondary'}
                      size="sm"
                      icon={voice.isRecording ? MicOff : Mic}
                      onClick={voice.isRecording ? voice.stop : voice.start}
                    >
                      {voice.isRecording ? 'Parar Voz' : 'Ditar Explicação'}
                    </Button>
                  )}
                </div>
                <textarea
                  id="feynman-explanation"
                  rows={7}
                  value={explanation}
                  onChange={(e) => setExplanation(e.target.value)}
                  placeholder="Explique como se estivesse ensinando a um colega: use linguagem simples, evite jargões sem definição e dê um exemplo prático..."
                  className="w-full resize-y rounded-lg border border-slate-300 bg-white px-3.5 py-2.5 text-sm leading-relaxed text-notebook-ink placeholder:text-slate-400 focus:border-notebook-accent focus:outline-none focus:ring-2 focus:ring-notebook-accent/30"
                />
                <div className="mt-1 flex items-center justify-between text-xs text-slate-500">
                  <span>{explanation.trim().length} caracteres</span>
                  {voice.error && <span className="text-red-600">{voice.error}</span>}
                </div>
              </div>

              {formError && (
                <div
                  role="alert"
                  className="rounded-lg border border-red-200 bg-red-50 px-3.5 py-2.5 text-sm text-red-700"
                >
                  {formError}
                </div>
              )}

              <div className="flex items-center justify-end gap-3 pt-1">
                <Button
                  type="submit"
                  variant="primary"
                  size="md"
                  icon={isSubmitting ? Loader2 : Send}
                  disabled={isSubmitting}
                >
                  {isSubmitting ? 'Avaliando explicação...' : 'Enviar para Avaliação'}
                </Button>
              </div>
            </div>
          </form>

          {/* Notebook Reference Box (visible when Com consulta is active) */}
          {withConsultation && (
            <section
              aria-label="Consulta às Anotações do Caderno"
              className="rounded-xl border border-amber-200 bg-amber-50/50 p-5 shadow-sm"
            >
              <div className="mb-3 flex flex-wrap items-center justify-between gap-2">
                <h2 className="flex items-center gap-2 text-base font-semibold text-amber-950">
                  <BookOpen
                    className="h-5 w-5 text-amber-700"
                    aria-hidden="true"
                  />
                  Consulta às Anotações do Caderno
                </h2>
                <Badge variant="yellow">{courseCode}</Badge>
              </div>

              {isLoadingNotebookPages && (
                <div className="flex items-center gap-2 py-4 text-sm text-amber-900/80">
                  <Loader2 className="h-4 w-4 animate-spin" aria-hidden="true" />
                  Carregando anotações salvas de {courseCode}...
                </div>
              )}

              {isNotebookPagesError && (
                <p className="rounded-lg border border-red-200 bg-red-50 px-3 py-2 text-xs text-red-700">
                  Não foi possível carregar as anotações do caderno para esta
                  disciplina.
                </p>
              )}

              {!isLoadingNotebookPages &&
                !isNotebookPagesError &&
                notebookPages.length === 0 && (
                  <p className="rounded-lg border border-dashed border-amber-300 bg-white/70 px-3.5 py-4 text-center text-xs text-amber-900/80">
                    Nenhuma anotação salva no caderno para {courseCode} ainda.
                  </p>
                )}

              {!isLoadingNotebookPages &&
                !isNotebookPagesError &&
                notebookPages.length > 0 && (
                  <ul className="space-y-2.5">
                    {notebookPages.map((page) => (
                      <li
                        key={page.id}
                        className="rounded-lg border border-amber-200/80 bg-white/90 p-3"
                      >
                        <div className="flex flex-wrap items-center justify-between gap-2">
                          <span className="flex items-center gap-1.5 text-sm font-semibold text-notebook-ink">
                            <FileText
                              className="h-4 w-4 text-amber-700"
                              aria-hidden="true"
                            />
                            {page.conceptTitle}
                          </span>
                          {page.videoTimestampSeconds > 0 &&
                            page.renderTimestampBadge()}
                        </div>
                        {page.latexBlocks.length > 0 && (
                          <div className="mt-2 flex flex-wrap gap-1.5">
                            {page.latexBlocks.map((block, index) => (
                              <code
                                key={`${page.id}-latex-${index}`}
                                className="rounded bg-slate-100 px-2 py-0.5 font-mono text-xs text-slate-700"
                              >
                                {block}
                              </code>
                            ))}
                          </div>
                        )}
                      </li>
                    ))}
                  </ul>
                )}
            </section>
          )}

          {/* Support Canvas (Sketch / S Pen) */}
          <section
            aria-label="Canvas de Apoio (Esboço / S Pen)"
            className="rounded-xl border border-notebook-rule bg-white/90 p-4 shadow-sm"
          >
            <div className="flex items-center justify-between gap-2">
              <div className="flex items-center gap-2">
                <PenTool
                  className="h-5 w-5 text-notebook-accent"
                  aria-hidden="true"
                />
                <h2 className="text-base font-semibold text-notebook-ink">
                  Canvas de Apoio (Esboço / S Pen)
                </h2>
              </div>
              <Button
                type="button"
                variant="ghost"
                size="sm"
                icon={isCanvasExpanded ? ChevronUp : ChevronDown}
                onClick={() => setIsCanvasExpanded((prev) => !prev)}
              >
                {isCanvasExpanded ? 'Recolher' : 'Expandir'}
              </Button>
            </div>
            <p className="mt-1 text-xs text-slate-600">
              Use o rascunho livre para desenhar diagramas, vetores ou fórmulas
              enquanto estrutura sua explicação.
            </p>
            {isCanvasExpanded && (
              <div className="mt-3">
                <NotebookCanvas
                  title="Rascunho de Apoio — Feynman"
                  heightClass="h-[360px]"
                  onOpenLatex={() => setIsLatexModalOpen(true)}
                />
                <LatexEditorModal
                  isOpen={isLatexModalOpen}
                  onClose={() => setIsLatexModalOpen(false)}
                  onInsert={(formula) => {
                    setExplanation((prev) =>
                      prev.trim() ? `${prev.trim()}\n$$${formula}$$` : `$$${formula}$$`
                    );
                    setIsLatexModalOpen(false);
                  }}
                />
              </div>
            )}
          </section>

          {/* Evaluation Result Card */}
          {selectedSession && (
            <article
              aria-label="Resultado da Avaliação Feynman"
              className="rounded-xl border border-notebook-rule bg-white/95 p-5 shadow-sm"
            >
              <div className="flex flex-wrap items-start justify-between gap-3 border-b border-slate-200 pb-4">
                <div>
                  <div className="flex items-center gap-2">
                    <Badge variant="blue" icon={BookOpen}>
                      {selectedSession.courseCode}
                    </Badge>
                    {selectedSession.renderMasteryBadge()}
                  </div>
                  <h3 className="mt-2 text-lg font-bold text-notebook-ink">
                    {selectedSession.conceptTitle}
                  </h3>
                  <p className="text-xs text-slate-500">
                    Registrado em {selectedSession.formattedDate()}
                  </p>
                </div>

                {/* Clarity Score Display */}
                <div className="rounded-xl border border-slate-200 bg-slate-50 px-4 py-2.5 text-center">
                  <span className="block text-xs font-medium uppercase tracking-wide text-slate-500">
                    Clareza
                  </span>
                  <span
                    className={`text-3xl font-extrabold ${selectedSession.scoreColorClass()}`}
                  >
                    {selectedSession.isEvaluated()
                      ? selectedSession.clarityScore
                      : '—'}
                  </span>
                  <span className="text-xs text-slate-400">/100</span>
                </div>
              </div>

              {/* Score Progress Bar */}
              {selectedSession.isEvaluated() && (
                <div className="mt-4">
                  <div className="h-2.5 w-full overflow-hidden rounded-full bg-slate-200">
                    <div
                      className={`h-full rounded-full transition-all duration-500 ${selectedSession.scoreBarColorClass()}`}
                      style={{ width: `${selectedSession.clarityScore}%` }}
                    />
                  </div>
                </div>
              )}

              {/* Diagnostic Feedback */}
              <div className="mt-5 space-y-4">
                <div className="rounded-lg border border-slate-200 bg-slate-50/80 p-4">
                  <h4 className="mb-1.5 flex items-center gap-1.5 text-sm font-semibold text-notebook-ink">
                    <Sparkles
                      className="h-4 w-4 text-notebook-accent"
                      aria-hidden="true"
                    />
                    Feedback Diagnóstico
                  </h4>
                  <p className="text-sm leading-relaxed text-slate-700">
                    {selectedSession.feedbackSummary ||
                      'Esta sessão ainda não possui feedback diagnóstico.'}
                  </p>
                </div>

                {/* Socratic Guiding Question */}
                {selectedSession.guidingQuestion && (
                  <div className="rounded-lg border border-amber-200 bg-amber-50/80 p-4">
                    <h4 className="mb-1.5 flex items-center gap-1.5 text-sm font-semibold text-amber-900">
                      <HelpCircle
                        className="h-4 w-4 text-amber-700"
                        aria-hidden="true"
                      />
                      Pergunta Socrática Norteadora
                    </h4>
                    <p className="text-sm italic leading-relaxed text-amber-900">
                      &ldquo;{selectedSession.guidingQuestion}&rdquo;
                    </p>
                  </div>
                )}

                {/* Student Explanation Preview */}
                <details className="rounded-lg border border-slate-200 px-3.5 py-2.5 text-sm">
                  <summary className="cursor-pointer font-medium text-slate-700">
                    Ver sua explicação original
                  </summary>
                  <p className="mt-2 whitespace-pre-wrap text-slate-600">
                    {selectedSession.studentExplanation}
                  </p>
                </details>
              </div>
            </article>
          )}
        </section>

        {/* Right Column: Session History */}
        <aside className="lg:col-span-5">
          <div className="rounded-xl border border-notebook-rule bg-white/90 p-5 shadow-sm">
            <div className="mb-4 flex items-center justify-between gap-2">
              <h2 className="flex items-center gap-2 text-lg font-semibold text-notebook-ink">
                <History className="h-5 w-5 text-notebook-accent" aria-hidden="true" />
                Histórico de Sessões
              </h2>
              <select
                aria-label="Filtrar histórico por disciplina"
                value={historyFilterCourse}
                onChange={(e) => setHistoryFilterCourse(e.target.value)}
                className="rounded-lg border border-slate-300 bg-white px-2.5 py-1 text-xs text-notebook-ink focus:border-notebook-accent focus:outline-none"
              >
                <option value="">Todas</option>
                {COURSE_OPTIONS.map((course) => (
                  <option key={course.code} value={course.code}>
                    {course.code}
                  </option>
                ))}
              </select>
            </div>

            {isLoadingSessions && (
              <div className="flex items-center justify-center gap-2 py-10 text-sm text-slate-500">
                <Loader2 className="h-4 w-4 animate-spin" aria-hidden="true" />
                Carregando histórico...
              </div>
            )}

            {isSessionsError && (
              <div className="rounded-lg border border-red-200 bg-red-50 p-3 text-sm text-red-700">
                Não foi possível carregar o histórico de sessões.
              </div>
            )}

            {!isLoadingSessions && !isSessionsError && sessions.length === 0 && (
              <div className="rounded-lg border border-dashed border-slate-300 bg-slate-50/60 px-4 py-8 text-center">
                <Brain
                  className="mx-auto h-8 w-8 text-slate-400"
                  aria-hidden="true"
                />
                <p className="mt-2 text-sm font-medium text-slate-700">
                  Nenhuma sessão registrada ainda
                </p>
                <p className="mt-1 text-xs text-slate-500">
                  Escolha um conceito ao lado e explique com suas próprias palavras para
                  começar.
                </p>
              </div>
            )}

            {!isLoadingSessions && sessions.length > 0 && (
              <ul className="space-y-3">
                {sessions.map((session) => {
                  const isSelected = selectedSession?.id === session.id;
                  return (
                    <li
                      key={session.id}
                      className={`rounded-lg border p-3.5 transition-colors ${
                        isSelected
                          ? 'border-notebook-accent bg-blue-50/50'
                          : 'border-slate-200 bg-white hover:border-slate-300'
                      }`}
                    >
                      <div className="flex items-start justify-between gap-2">
                        <button
                          type="button"
                          onClick={() => setSelectedSession(session)}
                          className="flex-1 text-left"
                        >
                          <div className="flex flex-wrap items-center gap-1.5">
                            <Badge variant="neutral">{session.courseCode}</Badge>
                            {session.renderMasteryBadge()}
                          </div>
                          <p className="mt-1.5 font-semibold text-notebook-ink">
                            {session.conceptTitle}
                          </p>
                          <p className="mt-0.5 text-xs text-slate-500">
                            {session.formattedDate()}
                          </p>
                        </button>

                        <div className="flex flex-col items-end gap-2">
                          <span
                            className={`text-lg font-bold ${session.scoreColorClass()}`}
                          >
                            {session.isEvaluated()
                              ? `${session.clarityScore}%`
                              : '—'}
                          </span>
                          <div className="flex items-center gap-1">
                            {!session.isEvaluated() && (
                              <Button
                                type="button"
                                variant="secondary"
                                size="sm"
                                icon={Sparkles}
                                disabled={evaluateSession.isPending}
                                onClick={() => handleEvaluateExisting(session)}
                              >
                                Avaliar
                              </Button>
                            )}
                            <Button
                              type="button"
                              variant="ghost"
                              size="sm"
                              icon={Trash2}
                              aria-label={`Excluir sessão ${session.conceptTitle}`}
                              disabled={deleteSession.isPending}
                              onClick={() => handleDelete(session.id)}
                            />
                          </div>
                        </div>
                      </div>
                    </li>
                  );
                })}
              </ul>
            )}
          </div>
        </aside>
      </div>
    </div>
  );
}
