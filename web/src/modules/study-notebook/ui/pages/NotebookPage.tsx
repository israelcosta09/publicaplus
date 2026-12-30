import { useEffect, useMemo, useRef, useState } from 'react';
import { Link } from '@tanstack/react-router';
import {
  ArrowRight,
  BookOpen,
  Bookmark,
  Brain,
  CheckCircle2,
  ClipboardCheck,
  Clock,
  Eye,
  EyeOff,
  FileText,
  Network,
  Play,
  Plus,
  Save,
  Sigma,
  Trash2,
  Video,
} from 'lucide-react';
import { Button } from '@shared/ui/atoms/Button';
import { useDegreePlan } from '@modules/degree-planning/ui/queries/useDegreePlan';
import { useCoursePreparationStatus } from '@modules/study-notebook/ui/queries/useCoursePreparation';
import { useCuratedCourses } from '@modules/course-curation/ui/queries/useCuratedCourses';
import { NotebookPageEntity } from '@modules/study-notebook/entities/NotebookPageEntity';
import {
  useCreateNotebookPage,
  useNotebookPages,
  useUpdateNotebookPage,
} from '@modules/study-notebook/ui/queries/useNotebookPages';
import {
  useCreateIndexedVideo,
  useDeleteIndexedVideo,
  useIndexedVideos,
} from '@modules/study-notebook/ui/queries/useVideoIndex';
import { NotebookCanvas } from '@modules/study-notebook/ui/organisms/NotebookCanvas';
import { LatexEditorModal } from '@modules/study-notebook/ui/organisms/LatexEditorModal';
import { GuidedExerciseWorkspace } from '@modules/study-notebook/ui/organisms/GuidedExerciseWorkspace';

const COURSE_TABS = [
  { code: 'FVV', name: 'Funções de Várias Variáveis' },
  { code: 'GA', name: 'Geometria Analítica' },
  { code: 'FEMEC', name: 'Fenômenos Mecânicos' },
  { code: 'AL', name: 'Álgebra Linear' },
] as const;

type CourseCode = (typeof COURSE_TABS)[number]['code'];

const DEFAULT_CONCEPTS: Record<CourseCode, string[]> = {
  FVV: [
    'Derivadas Parciais e Gradiente',
    'Plano Tangente e Diferenciabilidade',
    'Regra da Cadeia em ℝⁿ',
  ],
  GA: [
    'Produto Escalar e Projeção Ortogonal',
    'Equação Vetorial da Reta e do Plano',
  ],
  FEMEC: [
    'Leis de Newton e Diagrama de Corpo Livre',
    'Trabalho e Energia Mecânica',
  ],
  AL: [
    'Espaços Vetoriais e Base',
    'Autovalores e Autovetores',
  ],
};

const STUDY_CYCLE_TABS = [
  { id: 'notes', label: '1. Anotações & Vídeo', icon: BookOpen },
  { id: 'list', label: '2. Lista Guiada & OCR', icon: FileText },
  { id: 'feynman', label: '3. Validação (Feynman)', icon: Brain },
  { id: 'mindmap', label: '4. Mapa Mental', icon: Network },
] as const;

type StudyCycleTab = (typeof STUDY_CYCLE_TABS)[number]['id'];

const DEFAULT_VIDEO_URL = 'https://www.youtube.com/watch?v=publicaplus-fvv-01';
const DEFAULT_TIMESTAMP_SECONDS = 14 * 60 + 22; // 14:22

const DEFAULT_VIDEO_BOOKMARKS = [
  { label: 'Definição', seconds: 3 * 60 + 15 },
  { label: 'Exemplo guiado', seconds: 14 * 60 + 22 },
  { label: 'Resumo final', seconds: 26 * 60 + 40 },
] as const;

function extractYouTubeId(url: string): string | null {
  if (!url) return null;
  const watchMatch = url.match(/[?&]v=([a-zA-Z0-9_-]{11})/);
  if (watchMatch) return watchMatch[1];
  const shortMatch = url.match(/youtu\.be\/([a-zA-Z0-9_-]{11})/);
  if (shortMatch) return shortMatch[1];
  const embedMatch = url.match(/youtube\.com\/embed\/([a-zA-Z0-9_-]{11})/);
  if (embedMatch) return embedMatch[1];
  return null;
}

function parseTimestampInput(value: string): number | null {
  const parts = value
    .trim()
    .split(':')
    .map((part) => Number(part));
  if (parts.some((n) => !Number.isFinite(n) || n < 0)) {
    return null;
  }
  if (parts.length === 1) {
    return Math.floor(parts[0]);
  }
  if (parts.length === 2) {
    return Math.floor(parts[0] * 60 + parts[1]);
  }
  if (parts.length === 3) {
    return Math.floor(parts[0] * 3600 + parts[1] * 60 + parts[2]);
  }
  return null;
}

export function NotebookPage() {
  const { data: degreePlan } = useDegreePlan();
  const { data: curatedCourses = [] } = useCuratedCourses();
  const dynamicCourseTabs = useMemo(() => {
    const planned = degreePlan?.currentQuarterCourses() ?? [];
    const currentQuarter = degreePlan?.currentQuarter;
    const merged = new Map<string, { code: string; name: string }>();

    for (const c of planned) {
      merged.set(c.courseCode.toUpperCase(), {
        code: c.courseCode,
        name: c.courseName,
      });
    }
    for (const c of curatedCourses) {
      if (!currentQuarter || c.quarter === currentQuarter) {
        if (!merged.has(c.courseCode.toUpperCase())) {
          merged.set(c.courseCode.toUpperCase(), {
            code: c.courseCode,
            name: c.courseName,
          });
        }
      }
    }

    if (merged.size === 0) {
      return COURSE_TABS.map((c) => ({
        code: c.code as string,
        name: c.name as string,
      }));
    }
    return Array.from(merged.values());
  }, [degreePlan, curatedCourses]);

  const [selectedCourse, setSelectedCourse] = useState<string>('FVV');
  const [activeCycleTab, setActiveCycleTab] = useState<StudyCycleTab>('notes');
  const [selectedConcept, setSelectedConcept] = useState<string>(
    DEFAULT_CONCEPTS.FVV[0]
  );
  const [customConcepts, setCustomConcepts] = useState<
    Record<string, string[]>
  >({
    FVV: [],
    GA: [],
    FEMEC: [],
    AL: [],
  });
  const [isAddingConcept, setIsAddingConcept] = useState(false);
  const [newConceptName, setNewConceptName] = useState('');
  const [activePageId, setActivePageId] = useState<string | null>(null);
  const [sceneJson, setSceneJson] = useState<string>('{}');
  const [latexBlocks, setLatexBlocks] = useState<string[]>([]);
  const [videoUrl, setVideoUrl] = useState<string>(DEFAULT_VIDEO_URL);
  const [videoTitle, setVideoTitle] = useState<string>(DEFAULT_CONCEPTS.FVV[0]);
  const [videoTimestampSeconds, setVideoTimestampSeconds] = useState<number>(
    DEFAULT_TIMESTAMP_SECONDS
  );
  const [isVideoVisible, setIsVideoVisible] = useState<boolean>(true);
  const [isLatexModalOpen, setIsLatexModalOpen] = useState<boolean>(false);
  const [saveFeedback, setSaveFeedback] = useState<string | null>(null);
  const [bookmarkFeedback, setBookmarkFeedback] = useState<string | null>(null);
  const isDirtyRef = useRef(false);

  const { data: savedPages = [], isLoading } = useNotebookPages(selectedCourse);
  const createPageMutation = useCreateNotebookPage();
  const updatePageMutation = useUpdateNotebookPage();
  const { data: indexedVideos = [], isLoading: isLoadingIndexedVideos } =
    useIndexedVideos(selectedCourse, selectedConcept);
  const { data: preparationStatus } = useCoursePreparationStatus(selectedCourse);
  const createIndexedVideoMutation = useCreateIndexedVideo();
  const deleteIndexedVideoMutation = useDeleteIndexedVideo();

  const conceptItems = useMemo(() => {
    const matchingCurated = curatedCourses
      .filter(
        (c) => c.courseCode.toUpperCase() === selectedCourse.toUpperCase()
      )
      .at(-1);
    const curatedConceptTitles = matchingCurated
      ? [...matchingCurated.concepts]
          .sort((a, b) => a.orderIndex - b.orderIndex)
          .map((c) => c.title)
          .filter(Boolean)
      : [];

    const defaults =
      curatedConceptTitles.length > 0
        ? curatedConceptTitles
        : (DEFAULT_CONCEPTS[selectedCourse as CourseCode] ?? [
            `Fundamentos de ${selectedCourse}`,
            `Aplicações de ${selectedCourse}`,
          ]);
    const fromApi = savedPages.map((page) => page.conceptTitle);
    const custom = customConcepts[selectedCourse] ?? [];
    const merged = Array.from(new Set([...defaults, ...fromApi, ...custom]));
    return merged;
  }, [selectedCourse, savedPages, customConcepts, curatedCourses]);

  useEffect(() => {
    if (conceptItems.length > 0 && !conceptItems.includes(selectedConcept)) {
      setSelectedConcept(conceptItems[0]);
    }
  }, [conceptItems, selectedConcept]);

  const currentPageEntity = useMemo(() => {
    return new NotebookPageEntity({
      id: activePageId ?? '',
      courseCode: selectedCourse,
      conceptTitle: selectedConcept,
      sceneJson,
      latexBlocks,
      videoUrl,
      videoTimestampSeconds,
    });
  }, [
    activePageId,
    selectedCourse,
    selectedConcept,
    sceneJson,
    latexBlocks,
    videoUrl,
    videoTimestampSeconds,
  ]);

  useEffect(() => {
    if (
      dynamicCourseTabs.length > 0 &&
      !dynamicCourseTabs.some((t) => t.code === selectedCourse)
    ) {
      const nextCode = dynamicCourseTabs[0].code;
      setSelectedCourse(nextCode);
      const nextDefaults = DEFAULT_CONCEPTS[nextCode as CourseCode] ?? [
        `Fundamentos de ${nextCode}`,
      ];
      setSelectedConcept(nextDefaults[0]);
    }
  }, [dynamicCourseTabs, selectedCourse]);

  useEffect(() => {
    if (indexedVideos.length > 0 && !activePageId) {
      const first = indexedVideos[0];
      setVideoUrl(first.videoUrl);
      setVideoTitle(first.videoTitle);
      setVideoTimestampSeconds(first.timestampSeconds);
    }
  }, [indexedVideos, activePageId]);

  useEffect(() => {
    isDirtyRef.current = false;
    setVideoTitle(selectedConcept);
    setBookmarkFeedback(null);
    const matched = savedPages.find(
      (page) => page.conceptTitle === selectedConcept
    );
    if (matched) {
      setActivePageId(matched.id);
      setSceneJson(matched.sceneJson);
      setLatexBlocks(matched.latexBlocks);
      setVideoUrl(matched.videoUrl ?? DEFAULT_VIDEO_URL);
      setVideoTimestampSeconds(
        matched.videoTimestampSeconds || DEFAULT_TIMESTAMP_SECONDS
      );
    } else {
      setActivePageId(null);
      setSceneJson('{}');
      setLatexBlocks([]);
      setVideoUrl(DEFAULT_VIDEO_URL);
      setVideoTimestampSeconds(DEFAULT_TIMESTAMP_SECONDS);
    }
  }, [selectedConcept, savedPages]);

  const handleSelectCourse = (courseCode: string) => {
    setSelectedCourse(courseCode);
    const nextDefaults = DEFAULT_CONCEPTS[courseCode as CourseCode] ?? [
      `Fundamentos de ${courseCode}`,
    ];
    setSelectedConcept(nextDefaults[0]);
    setSaveFeedback(null);
  };

  const handleInsertLatex = (formula: string) => {
    isDirtyRef.current = true;
    setLatexBlocks((prev) => [...prev, formula]);
    setSaveFeedback(null);
  };

  const handleRemoveLatex = (indexToRemove: number) => {
    isDirtyRef.current = true;
    setLatexBlocks((prev) => prev.filter((_, idx) => idx !== indexToRemove));
    setSaveFeedback(null);
  };

  const handleSaveSheet = async () => {
    setSaveFeedback(null);
    const payload = {
      courseCode: selectedCourse,
      conceptTitle: selectedConcept,
      sceneJson,
      latexBlocksJson: JSON.stringify(latexBlocks),
      videoUrl: videoUrl.trim() || undefined,
      videoTimestampSeconds,
    };

    try {
      if (activePageId) {
        const updated = await updatePageMutation.mutateAsync({
          id: activePageId,
          payload,
        });
        setActivePageId(updated.id);
      } else {
        const created = await createPageMutation.mutateAsync(payload);
        setActivePageId(created.id);
      }
      isDirtyRef.current = false;
      setSaveFeedback('Salvo automaticamente');
    } catch {
      setSaveFeedback('Erro ao salvar automaticamente.');
    }
  };

  useEffect(() => {
    if (!isDirtyRef.current) return;
    const timer = window.setTimeout(() => {
      if (isDirtyRef.current) {
        void handleSaveSheet();
      }
    }, 1200);
    return () => window.clearTimeout(timer);
  }, [sceneJson, latexBlocks, selectedCourse, selectedConcept]);

  const handleSaveVideoBookmark = async () => {
    setBookmarkFeedback(null);
    const trimmedUrl = videoUrl.trim();
    const trimmedTitle = videoTitle.trim() || selectedConcept;
    if (trimmedUrl.length < 5) {
      setBookmarkFeedback('Informe uma URL válida para salvar o marcador.');
      return;
    }

    try {
      await createIndexedVideoMutation.mutateAsync({
        courseCode: selectedCourse,
        conceptTitle: selectedConcept,
        videoUrl: trimmedUrl,
        videoTitle: trimmedTitle,
        timestampSeconds: videoTimestampSeconds,
      });
      setBookmarkFeedback(
        `Marcador salvo em ${currentPageEntity.formattedTimestamp()}.`
      );
    } catch {
      setBookmarkFeedback(
        'Não foi possível salvar o marcador. Tente novamente.'
      );
    }
  };

  const handleDeleteVideoBookmark = async (id: string) => {
    setBookmarkFeedback(null);
    try {
      await deleteIndexedVideoMutation.mutateAsync(id);
    } catch {
      setBookmarkFeedback('Não foi possível remover o marcador.');
    }
  };

  const isSaving = createPageMutation.isPending || updatePageMutation.isPending;

  return (
    <section className="space-y-4">
      {/* Abas das Matérias no topo */}
      <div
        className="flex flex-wrap items-center justify-between gap-3 border-b border-notebook-rule pb-3"
        role="tablist"
        aria-label="Matérias do Caderno"
      >
        <div className="flex flex-wrap items-center gap-2">
          {dynamicCourseTabs.map((course) => {
            const isActive = course.code === selectedCourse;
            return (
              <button
                key={course.code}
                type="button"
                role="tab"
                aria-selected={isActive}
                title={course.name}
                onClick={() => handleSelectCourse(course.code as CourseCode)}
                className={`rounded-lg px-3.5 py-1.5 text-sm font-semibold transition-colors ${
                  isActive
                    ? 'bg-notebook-ink text-white shadow-sm'
                    : 'border border-notebook-rule bg-white/80 text-notebook-ink hover:bg-slate-100'
                }`}
              >
                {course.code}
              </button>
            );
          })}
        </div>

        <div className="flex items-center gap-2">
          <Button
            variant="secondary"
            size="sm"
            icon={isVideoVisible ? EyeOff : Eye}
            onClick={() => setIsVideoVisible((prev) => !prev)}
          >
            {isVideoVisible ? 'Ocultar vídeo' : 'Mostrar vídeo'}
          </Button>

          <span
            role="status"
            className="inline-flex items-center gap-1.5 rounded-lg border border-notebook-rule bg-white/80 px-3 py-1.5 text-xs font-medium text-slate-600"
          >
            {isSaving ? (
              <>
                <Save className="h-3.5 w-3.5 animate-pulse text-notebook-accent" aria-hidden="true" />
                Salvando...
              </>
            ) : (
              <>
                <CheckCircle2 className="h-3.5 w-3.5 text-emerald-600" aria-hidden="true" />
                {saveFeedback ?? 'Salvamento automático ativo'}
              </>
            )}
          </span>
        </div>
      </div>

      {/* Workspace Integrado: Índice de Conceitos fixo à esquerda + Área do Ciclo */}
      <div className="grid grid-cols-1 gap-4 lg:grid-cols-[240px_minmax(0,1fr)]">
        {/* Índice de Conceitos fixo à esquerda */}
        <aside
          aria-label="Índice de Conceitos"
          className="rounded-xl border border-notebook-rule bg-white/85 p-3 shadow-sm h-fit"
        >
          <div className="mb-2 flex items-center justify-between border-b border-notebook-rule pb-2">
            <h2 className="text-xs font-semibold uppercase tracking-wide text-slate-600">
              Índice de Conceitos
            </h2>
            <span className="rounded bg-notebook-paper px-1.5 py-0.5 text-[11px] font-semibold text-notebook-ink">
              {selectedCourse}
            </span>
          </div>

          {isLoading ? (
            <p className="py-3 text-xs text-slate-500">Carregando conceitos...</p>
          ) : (
            <ul className="space-y-1">
              {conceptItems.map((concept) => {
                const isSelected = concept === selectedConcept;
                const isSaved = savedPages.some(
                  (page) => page.conceptTitle === concept
                );
                return (
                  <li key={concept}>
                    <button
                      type="button"
                      onClick={() => {
                        setSelectedConcept(concept);
                        setSaveFeedback(null);
                      }}
                      className={`flex w-full items-center justify-between rounded-lg px-2.5 py-2 text-left text-xs font-medium transition-colors ${
                        isSelected
                          ? 'bg-notebook-accent/15 text-notebook-accent font-semibold'
                          : 'text-notebook-ink hover:bg-slate-100'
                      }`}
                    >
                      <span className="line-clamp-2">{concept}</span>
                      {isSaved && (
                        <CheckCircle2
                          className="ml-1.5 h-3.5 w-3.5 shrink-0 text-emerald-600"
                          aria-label="Salvo"
                        />
                      )}
                    </button>
                  </li>
                );
              })}
            </ul>
          )}

          {isAddingConcept ? (
            <form
              className="mt-3 space-y-2"
              onSubmit={(event) => {
                event.preventDefault();
                const trimmed = newConceptName.trim();
                if (!trimmed) return;
                setCustomConcepts((prev) => ({
                  ...prev,
                  [selectedCourse]: Array.from(
                    new Set([...(prev[selectedCourse] ?? []), trimmed])
                  ),
                }));
                setSelectedConcept(trimmed);
                setActivePageId(null);
                setSaveFeedback(null);
                setNewConceptName('');
                setIsAddingConcept(false);
              }}
            >
              <input
                type="text"
                autoFocus
                value={newConceptName}
                onChange={(e) => setNewConceptName(e.target.value)}
                placeholder="Nome do novo conceito..."
                className="w-full rounded-lg border border-notebook-accent bg-white px-2.5 py-1.5 text-xs text-notebook-ink focus:outline-none"
              />
              <div className="flex gap-1.5">
                <button
                  type="submit"
                  className="flex-1 rounded-lg bg-notebook-accent px-2 py-1 text-xs font-semibold text-white hover:opacity-90"
                >
                  Adicionar
                </button>
                <button
                  type="button"
                  onClick={() => {
                    setIsAddingConcept(false);
                    setNewConceptName('');
                  }}
                  className="rounded-lg border border-notebook-rule px-2 py-1 text-xs text-slate-600 hover:bg-slate-100"
                >
                  Cancelar
                </button>
              </div>
            </form>
          ) : (
            <button
              type="button"
              onClick={() => setIsAddingConcept(true)}
              className="mt-3 inline-flex w-full items-center justify-center gap-1.5 rounded-lg border border-dashed border-notebook-rule px-2.5 py-1.5 text-xs font-medium text-slate-600 hover:bg-notebook-paper hover:text-notebook-ink"
            >
              <Plus className="h-3.5 w-3.5" aria-hidden="true" />
              Novo conceito
            </button>
          )}
        </aside>

        {/* Área principal do Ciclo de Estudos */}
        <div className="min-w-0 space-y-4">
          {/* 4 abas do Ciclo de Estudos */}
          <div
            className="flex flex-wrap items-center gap-2 border-b border-notebook-rule pb-3"
            role="tablist"
            aria-label="Ciclo de Estudos"
          >
            {STUDY_CYCLE_TABS.map((tab) => {
              const Icon = tab.icon;
              const isSelected = tab.id === activeCycleTab;
              return (
                <button
                  key={tab.id}
                  type="button"
                  role="tab"
                  aria-selected={isSelected}
                  onClick={() => setActiveCycleTab(tab.id)}
                  className={`inline-flex items-center gap-2 rounded-lg px-3 py-2 text-sm font-medium transition-colors ${
                    isSelected
                      ? 'bg-notebook-accent text-white shadow-sm'
                      : 'border border-notebook-rule bg-white/80 text-notebook-ink hover:bg-slate-100'
                  }`}
                >
                  <Icon className="h-4 w-4" aria-hidden="true" />
                  {tab.label}
                </button>
              );
            })}
          </div>

          {preparationStatus?.status === 'PREPARING' && (
            <div
              role="status"
              className="rounded-xl border border-sky-200 bg-sky-50/90 p-3.5 shadow-xs space-y-2"
            >
              <div className="flex items-center justify-between gap-2 text-xs font-semibold text-sky-900">
                <span>
                  Preparando conteúdos de {selectedCourse} com IA ({preparationStatus.completedTasks}/
                  {preparationStatus.totalTasks}) — {preparationStatus.currentStep}
                </span>
                <span>{preparationStatus.percentage}%</span>
              </div>
              <div className="h-2 w-full overflow-hidden rounded-full bg-sky-200">
                <div
                  className="h-full rounded-full bg-notebook-accent transition-all duration-500"
                  style={{ width: `${preparationStatus.percentage}%` }}
                />
              </div>
            </div>
          )}

          {saveFeedback && (
            <div
              role="status"
              className="rounded-lg border border-emerald-200 bg-emerald-50 px-3 py-2 text-sm font-medium text-emerald-800"
            >
              {saveFeedback}
            </div>
          )}

          {activeCycleTab === 'notes' ? (
            <div
              className={`grid grid-cols-1 gap-4 ${
                isVideoVisible ? 'xl:grid-cols-[minmax(0,1fr)_320px]' : ''
              }`}
            >
              {/* Folha Excalidraw + Blocos LaTeX */}
              <div className="min-w-0 space-y-3">
                <NotebookCanvas
                  key={`${selectedCourse}-${selectedConcept}`}
                  title={`${selectedCourse} — ${selectedConcept}`}
                  initialSceneJson={sceneJson}
                  onOpenLatex={() => setIsLatexModalOpen(true)}
                  onSceneChange={(nextJson) => {
                    isDirtyRef.current = true;
                    setSceneJson(nextJson);
                  }}
                />

                {/* Blocos LaTeX inseridos na folha */}
                <div className="rounded-xl border border-notebook-rule bg-white/90 p-3 shadow-sm">
                  <div className="mb-2 flex items-center justify-between">
                    <div className="flex items-center gap-2">
                      <Sigma
                        className="h-4 w-4 text-notebook-accent"
                        aria-hidden="true"
                      />
                      <h3 className="text-sm font-semibold text-notebook-ink">
                        Blocos LaTeX na Folha
                      </h3>
                    </div>
                    <Button
                      variant="secondary"
                      size="sm"
                      icon={Sigma}
                      onClick={() => setIsLatexModalOpen(true)}
                    >
                      Adicionar fórmula
                    </Button>
                  </div>

                  {latexBlocks.length === 0 ? (
                    <p className="text-xs text-slate-500">
                      Nenhuma fórmula inserida ainda. Clique em &quot;LaTeX&quot; na
                      barra da S Pen para adicionar.
                    </p>
                  ) : (
                    <ul className="space-y-2">
                      {latexBlocks.map((formula, index) => (
                        <li
                          key={`${formula}-${index}`}
                          className="flex items-center justify-between gap-2 rounded-lg border border-notebook-rule bg-notebook-paper/70 px-3 py-2"
                        >
                          <code className="break-all font-mono text-sm font-semibold text-notebook-ink">
                            {formula}
                          </code>
                          <button
                            type="button"
                            onClick={() => handleRemoveLatex(index)}
                            aria-label="Remover fórmula LaTeX"
                            className="rounded p-1 text-slate-500 hover:bg-white hover:text-red-600"
                          >
                            <Trash2 className="h-4 w-4" aria-hidden="true" />
                          </button>
                        </li>
                      ))}
                    </ul>
                  )}
                </div>
              </div>

              {/* Painel lateral retrátil de Videoaula no minuto exato */}
              {isVideoVisible && (
                <aside
                  aria-label="Painel de Videoaula"
                  className="rounded-xl border border-notebook-rule bg-white/90 p-3 shadow-sm h-fit space-y-3"
                >
                  <div className="flex items-center justify-between border-b border-notebook-rule pb-2">
                    <div className="flex items-center gap-2">
                      <Video
                        className="h-4 w-4 text-notebook-accent"
                        aria-hidden="true"
                      />
                      <h3 className="text-sm font-semibold text-notebook-ink">
                        Videoaula
                      </h3>
                    </div>
                    {currentPageEntity.renderTimestampBadge()}
                  </div>

                  {(() => {
                    const ytId = extractYouTubeId(videoUrl);
                    if (ytId) {
                      return (
                        <div className="relative aspect-video w-full overflow-hidden rounded-lg bg-slate-900">
                          <iframe
                            key={`${ytId}-${videoTimestampSeconds}`}
                            src={`https://www.youtube.com/embed/${ytId}?start=${videoTimestampSeconds}&rel=0`}
                            title={videoTitle || selectedConcept}
                            allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture"
                            allowFullScreen
                            className="h-full w-full border-0"
                          />
                        </div>
                      );
                    }
                    return (
                      <div className="relative flex aspect-video w-full flex-col items-center justify-center rounded-lg bg-slate-900 text-white overflow-hidden">
                        <Play
                          className="h-10 w-10 text-white/90"
                          aria-hidden="true"
                        />
                        <span className="mt-2 text-xs font-medium text-slate-200">
                          Reproduzindo a partir de{' '}
                          {currentPageEntity.formattedTimestamp()}
                        </span>
                      </div>
                    );
                  })()}

                  <details className="rounded-lg border border-notebook-rule/80 bg-notebook-paper/40 p-2">
                    <summary className="cursor-pointer text-xs font-medium text-slate-600 hover:text-notebook-ink">
                      Trocar vídeo ou adicionar marcador manual
                    </summary>
                    <div className="mt-2.5 space-y-2.5">
                  <div className="space-y-1.5">
                    <label
                      htmlFor="notebook-video-title"
                      className="block text-xs font-medium text-slate-600"
                    >
                      Título da videoaula
                    </label>
                    <input
                      id="notebook-video-title"
                      type="text"
                      value={videoTitle}
                      onChange={(event) => setVideoTitle(event.target.value)}
                      placeholder={selectedConcept}
                      className="w-full rounded-lg border border-notebook-rule bg-white px-2.5 py-1.5 text-xs text-notebook-ink focus:border-notebook-accent focus:outline-none"
                    />
                  </div>

                  <div className="space-y-1.5">
                    <label
                      htmlFor="notebook-video-url"
                      className="block text-xs font-medium text-slate-600"
                    >
                      URL da videoaula
                    </label>
                    <input
                      id="notebook-video-url"
                      type="url"
                      value={videoUrl}
                      onChange={(event) => setVideoUrl(event.target.value)}
                      className="w-full rounded-lg border border-notebook-rule bg-white px-2.5 py-1.5 text-xs text-notebook-ink focus:border-notebook-accent focus:outline-none"
                    />
                  </div>

                  <div className="space-y-1.5">
                    <label
                      htmlFor="notebook-video-timestamp"
                      className="flex items-center gap-1 text-xs font-medium text-slate-600"
                    >
                      <Clock className="h-3.5 w-3.5" aria-hidden="true" />
                      Minuto marcado (mm:ss)
                    </label>
                    <input
                      id="notebook-video-timestamp"
                      type="text"
                      defaultValue={currentPageEntity.formattedTimestamp()}
                      key={videoTimestampSeconds}
                      onBlur={(event) => {
                        const parsed = parseTimestampInput(event.target.value);
                        if (parsed !== null) {
                          setVideoTimestampSeconds(parsed);
                        }
                      }}
                      placeholder="14:22"
                      className="w-full rounded-lg border border-notebook-rule bg-white px-2.5 py-1.5 font-mono text-xs text-notebook-ink focus:border-notebook-accent focus:outline-none"
                    />
                  </div>

                  <Button
                    variant="secondary"
                    size="sm"
                    icon={Plus}
                    disabled={createIndexedVideoMutation.isPending}
                    onClick={handleSaveVideoBookmark}
                    className="w-full justify-center"
                  >
                    {createIndexedVideoMutation.isPending
                      ? 'Salvando marcador...'
                      : '+ Salvar marcador no minuto'}
                  </Button>
                    </div>
                  </details>

                  {bookmarkFeedback && (
                    <p
                      role="status"
                      className="rounded-md bg-notebook-paper px-2 py-1 text-[11px] font-medium text-notebook-ink"
                    >
                      {bookmarkFeedback}
                    </p>
                  )}

                  <div className="space-y-1.5 border-t border-notebook-rule pt-2">
                    <span className="flex items-center gap-1 text-xs font-medium text-slate-600">
                      <Bookmark className="h-3.5 w-3.5" aria-hidden="true" />
                      Marcadores salvos ({indexedVideos.length})
                    </span>
                    {isLoadingIndexedVideos ? (
                      <p className="text-[11px] text-slate-500">
                        Carregando marcadores...
                      </p>
                    ) : indexedVideos.length === 0 ? (
                      <p className="text-[11px] text-slate-500">
                        Nenhum marcador salvo para este conceito.
                      </p>
                    ) : (
                      <ul className="space-y-1.5">
                        {indexedVideos.map((marker) => {
                          const isActive =
                            videoUrl === marker.videoUrl &&
                            videoTimestampSeconds === marker.timestampSeconds;
                          return (
                            <li
                              key={marker.id}
                              className={`flex items-center justify-between gap-1.5 rounded-lg border px-2 py-1.5 transition-colors ${
                                isActive
                                  ? 'border-notebook-accent bg-notebook-accent/10'
                                  : 'border-notebook-rule bg-notebook-paper/50 hover:bg-slate-50'
                              }`}
                            >
                              <button
                                type="button"
                                onClick={() => {
                                  setVideoUrl(marker.videoUrl);
                                  setVideoTitle(marker.videoTitle);
                                  setVideoTimestampSeconds(
                                    marker.timestampSeconds
                                  );
                                }}
                                className="flex min-w-0 flex-1 items-center gap-1.5 text-left"
                              >
                                {marker.renderTimestampBadge()}
                                <span className="truncate text-[11px] font-medium text-notebook-ink">
                                  {marker.videoTitle}
                                </span>
                              </button>
                              <button
                                type="button"
                                onClick={() =>
                                  handleDeleteVideoBookmark(marker.id)
                                }
                                disabled={deleteIndexedVideoMutation.isPending}
                                aria-label={`Remover marcador ${marker.videoTitle}`}
                                className="rounded p-0.5 text-slate-400 hover:bg-white hover:text-red-600"
                              >
                                <Trash2
                                  className="h-3.5 w-3.5"
                                  aria-hidden="true"
                                />
                              </button>
                            </li>
                          );
                        })}
                      </ul>
                    )}
                  </div>

                  <div className="space-y-1.5 border-t border-notebook-rule pt-2">
                    <span className="flex items-center gap-1 text-xs font-medium text-slate-600">
                      <Bookmark className="h-3.5 w-3.5" aria-hidden="true" />
                      Marcadores rápidos
                    </span>
                    <div className="flex flex-wrap gap-1.5">
                      {DEFAULT_VIDEO_BOOKMARKS.map((bookmark) => {
                        const mm = String(
                          Math.floor(bookmark.seconds / 60)
                        ).padStart(2, '0');
                        const ss = String(bookmark.seconds % 60).padStart(2, '0');
                        const isActive =
                          videoTimestampSeconds === bookmark.seconds;
                        return (
                          <button
                            key={bookmark.label}
                            type="button"
                            onClick={() =>
                              setVideoTimestampSeconds(bookmark.seconds)
                            }
                            className={`rounded-md border px-2 py-1 text-[11px] font-medium transition-colors ${
                              isActive
                                ? 'border-notebook-accent bg-notebook-accent/15 text-notebook-accent'
                                : 'border-notebook-rule bg-notebook-paper/60 text-notebook-ink hover:bg-slate-100'
                            }`}
                          >
                            {bookmark.label} ({mm}:{ss})
                          </button>
                        );
                      })}
                    </div>
                  </div>
                </aside>
              )}
            </div>
          ) : activeCycleTab === 'list' ? (
            <GuidedExerciseWorkspace
              courseCode={selectedCourse}
              conceptTitle={selectedConcept}
            />
          ) : activeCycleTab === 'feynman' ? (
            <div className="rounded-xl border border-notebook-rule bg-white/90 p-6 shadow-sm space-y-4">
              <div className="flex items-start gap-3">
                <div className="flex h-11 w-11 shrink-0 items-center justify-center rounded-xl bg-notebook-accent/10 text-notebook-accent">
                  <Brain className="h-6 w-6" aria-hidden="true" />
                </div>
                <div className="space-y-1">
                  <h3 className="text-lg font-bold text-notebook-ink">
                    Validação Ativa (Método Feynman)
                  </h3>
                  <p className="text-sm text-notebook-graphite">
                    Explique <strong>{selectedConcept}</strong> ({selectedCourse}) com
                    suas próprias palavras por voz ou texto com apoio do canvas para
                    identificar lacunas conceituais e consolidar o aprendizado.
                  </p>
                </div>
              </div>

              <div className="flex flex-wrap items-center gap-3 pt-1">
                <Link
                  to="/feynman"
                  className="inline-flex items-center gap-2 rounded-xl bg-notebook-accent px-4 py-2.5 text-sm font-semibold text-white transition-opacity hover:opacity-90"
                >
                  <span>Abrir Validação Ativa (Feynman) →</span>
                  <ArrowRight className="h-4 w-4" aria-hidden="true" />
                </Link>
              </div>
            </div>
          ) : (
            <div className="rounded-xl border border-notebook-rule bg-white/90 p-6 shadow-sm space-y-4">
              <div className="flex items-start gap-3">
                <div className="flex h-11 w-11 shrink-0 items-center justify-center rounded-xl bg-notebook-accent/10 text-notebook-accent">
                  <Network className="h-6 w-6" aria-hidden="true" />
                </div>
                <div className="space-y-1">
                  <h3 className="text-lg font-bold text-notebook-ink">
                    Mapa Mental da Disciplina &amp; Revisão de Prova
                  </h3>
                  <p className="text-sm text-notebook-graphite">
                    Visualize a conexão de <strong>{selectedConcept}</strong> (
                    {selectedCourse}) com os demais conceitos da disciplina, acompanhe
                    lacunas e revise antes da prova.
                  </p>
                </div>
              </div>

              <div className="flex flex-wrap items-center gap-3 pt-1">
                <Link
                  to="/mindmap"
                  className="inline-flex items-center gap-2 rounded-xl bg-notebook-accent px-4 py-2.5 text-sm font-semibold text-white transition-opacity hover:opacity-90"
                >
                  <span>Abrir Mapa Mental da Disciplina →</span>
                  <ArrowRight className="h-4 w-4" aria-hidden="true" />
                </Link>

                <Link
                  to="/exam-review"
                  className="inline-flex items-center gap-2 rounded-xl border border-notebook-rule bg-white px-4 py-2.5 text-sm font-semibold text-notebook-ink transition-colors hover:bg-notebook-paper"
                >
                  <ClipboardCheck className="h-4 w-4 text-notebook-accent" aria-hidden="true" />
                  <span>Modo Revisão de Prova</span>
                </Link>
              </div>
            </div>
          )}
        </div>
      </div>

      <LatexEditorModal
        isOpen={isLatexModalOpen}
        onClose={() => setIsLatexModalOpen(false)}
        onInsert={handleInsertLatex}
      />
    </section>
  );
}
