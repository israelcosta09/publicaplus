import { useEffect, useMemo, useRef, useState } from 'react';
import { Link } from '@tanstack/react-router';
import {
  AlertCircle,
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
  Loader2,
  Maximize2,
  Minimize2,
  Network,
  Play,
  Plus,
  Save,
  Sigma,
  Sparkles,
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
import {
  SocraticVoiceTutorPanel,
  type PersistedSocraticSession,
} from '@modules/study-notebook/ui/organisms/SocraticVoiceTutorPanel';

const STUDY_CYCLE_TABS = [
  { id: 'notes', label: '1. Anotações & Vídeo', icon: BookOpen },
  { id: 'list', label: '2. Lista Guiada & OCR', icon: FileText },
  { id: 'feynman', label: '3. Validação (Feynman)', icon: Brain },
  { id: 'mindmap', label: '4. Mapa Mental', icon: Network },
] as const;

type StudyCycleTab = (typeof STUDY_CYCLE_TABS)[number]['id'];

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

    return Array.from(merged.values());
  }, [degreePlan, curatedCourses]);

  const urlCourseCode = useMemo(() => {
    if (typeof window === 'undefined') return null;
    const params = new URLSearchParams(window.location.search);
    return params.get('course')?.trim() || null;
  }, []);

  const [selectedCourse, setSelectedCourse] = useState<string>(
    urlCourseCode || ''
  );
  const [activeCycleTab, setActiveCycleTab] = useState<StudyCycleTab>('notes');
  const [selectedConcept, setSelectedConcept] = useState<string>('');
  const [customConcepts, setCustomConcepts] = useState<
    Record<string, string[]>
  >({});
  const [isAddingConcept, setIsAddingConcept] = useState(false);
  const [newConceptName, setNewConceptName] = useState('');
  const [activePageId, setActivePageId] = useState<string | null>(null);
  const [sceneJson, setSceneJson] = useState<string>('{}');
  const [socraticSession, setSocraticSession] =
    useState<PersistedSocraticSession | null>(null);
  const socraticSessionRef = useRef<PersistedSocraticSession | null>(null);
  const [latexBlocks, setLatexBlocks] = useState<string[]>([]);
  const [videoUrl, setVideoUrl] = useState<string>('');
  const [videoTitle, setVideoTitle] = useState<string>('');
  const [videoTimestampSeconds, setVideoTimestampSeconds] = useState<number>(0);
  const [isVideoVisible, setIsVideoVisible] = useState<boolean>(true);
  const [studyMode, setStudyMode] = useState<'tutor' | 'video'>('tutor');
  const [isTutorExpanded, setIsTutorExpanded] = useState<boolean>(true);
  const [tutorOffset, setTutorOffset] = useState<{ x: number; y: number }>({
    x: 0,
    y: 0,
  });
  const [tutorSize, setTutorSize] = useState<{ width: number; height: number }>({
    width: 360,
    height: 400,
  });
  const tutorDragRef = useRef<{
    startX: number;
    startY: number;
    originX: number;
    originY: number;
  } | null>(null);
  const tutorResizeRef = useRef<{
    startX: number;
    startY: number;
    originW: number;
    originH: number;
  } | null>(null);
  const [isFocusMode, setIsFocusMode] = useState<boolean>(false);

  const toggleFocusMode = () => {
    setIsFocusMode((prev) => {
      const next = !prev;
      if (typeof document !== 'undefined') {
        if (next && !document.fullscreenElement) {
          void document.documentElement.requestFullscreen?.().catch(() => {});
        } else if (!next && document.fullscreenElement) {
          void document.exitFullscreen?.().catch(() => {});
        }
      }
      return next;
    });
  };

  useEffect(() => {
    const handleFullscreenChange = () => {
      if (!document.fullscreenElement) {
        setIsFocusMode(false);
      }
    };
    document.addEventListener('fullscreenchange', handleFullscreenChange);
    return () =>
      document.removeEventListener('fullscreenchange', handleFullscreenChange);
  }, []);
  const [videoLayout, setVideoLayout] = useState<'side' | 'top'>('side');
  const [isLatexModalOpen, setIsLatexModalOpen] = useState<boolean>(false);
  const [saveFeedback, setSaveFeedback] = useState<string | null>(null);
  const [bookmarkFeedback, setBookmarkFeedback] = useState<string | null>(null);
  const isDirtyRef = useRef(false);
  const sceneJsonRef = useRef<string>('{}');
  const lastHydratedKeyRef = useRef<string>('');
  const saveTimerRef = useRef<number | null>(null);
  const insertLatexOnCanvasRef = useRef<((formula: string) => void) | null>(
    null
  );
  const exportCanvasImageRef = useRef<(() => Promise<string | null>) | null>(
    null
  );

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

    const fromApi = savedPages.map((page) => page.conceptTitle);
    const custom = customConcepts[selectedCourse] ?? [];
    const baseConcepts = fromApi.length > 0 ? fromApi : curatedConceptTitles;
    const merged = Array.from(new Set([...baseConcepts, ...custom]));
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
      !selectedCourse &&
      dynamicCourseTabs.length > 0
    ) {
      setSelectedCourse(dynamicCourseTabs[0].code);
      setSelectedConcept('');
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
    if (!selectedCourse || !selectedConcept) return;
    const hydrationKey = `${selectedCourse}:${selectedConcept}`;
    const matched = savedPages.find(
      (page) => page.conceptTitle === selectedConcept
    );
    // Only hydrate when switching concept/course or when initial saved page arrives — never overwrite active strokes on autosave refetch!
    if (
      lastHydratedKeyRef.current === hydrationKey &&
      (isDirtyRef.current || activePageId !== null)
    ) {
      return;
    }

    lastHydratedKeyRef.current = hydrationKey;
    isDirtyRef.current = false;
    setVideoTitle(selectedConcept);
    setBookmarkFeedback(null);
    if (matched) {
      setActivePageId(matched.id);
      setSceneJson(matched.sceneJson);
      sceneJsonRef.current = matched.sceneJson;
      try {
        const parsedScene = JSON.parse(matched.sceneJson);
        const restored = parsedScene?.socraticSession ?? null;
        setSocraticSession(restored);
        socraticSessionRef.current = restored;
      } catch {
        setSocraticSession(null);
        socraticSessionRef.current = null;
      }
      setLatexBlocks(matched.latexBlocks);
      setVideoUrl(matched.videoUrl ?? '');
      setVideoTimestampSeconds(matched.videoTimestampSeconds || 0);
    } else {
      setActivePageId(null);
      setSceneJson('{}');
      sceneJsonRef.current = '{}';
      setSocraticSession(null);
      setLatexBlocks([]);
      setVideoUrl('');
      setVideoTimestampSeconds(0);
    }
  }, [selectedCourse, selectedConcept, savedPages]);

  const handleInsertLatex = (formula: string) => {
    isDirtyRef.current = true;
    setLatexBlocks((prev) => [...prev, formula]);
    insertLatexOnCanvasRef.current?.(formula);
    setSaveFeedback(null);
  };

  const handleRemoveLatex = (indexToRemove: number) => {
    isDirtyRef.current = true;
    setLatexBlocks((prev) => prev.filter((_, idx) => idx !== indexToRemove));
    setSaveFeedback(null);
  };

  const handleSaveSheet = async () => {
    if (!selectedCourse.trim() || !selectedConcept.trim()) {
      return;
    }

    const activeSession = socraticSessionRef.current ?? socraticSession;
    let mergedSceneJson = sceneJsonRef.current || sceneJson;
    try {
      const parsed = JSON.parse(mergedSceneJson || '{}');
      mergedSceneJson = JSON.stringify({
        ...parsed,
        elements: Array.isArray(parsed?.elements) ? parsed.elements : [],
        ...(activeSession ? { socraticSession: activeSession } : {}),
      });
    } catch {
      mergedSceneJson = JSON.stringify({
        elements: [],
        ...(activeSession ? { socraticSession: activeSession } : {}),
      });
    }

    const payload = {
      courseCode: selectedCourse.trim(),
      conceptTitle: selectedConcept.trim(),
      sceneJson: mergedSceneJson,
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

  const scheduleAutosave = () => {
    if (!selectedCourse.trim() || !selectedConcept.trim()) return;
    if (saveTimerRef.current) {
      window.clearTimeout(saveTimerRef.current);
    }
    saveTimerRef.current = window.setTimeout(() => {
      if (isDirtyRef.current && selectedCourse.trim() && selectedConcept.trim()) {
        void handleSaveSheet();
      }
    }, 2500);
  };

  useEffect(() => {
    if (!isDirtyRef.current || !selectedCourse.trim() || !selectedConcept.trim()) {
      return;
    }
    scheduleAutosave();
    return () => {
      if (saveTimerRef.current) {
        window.clearTimeout(saveTimerRef.current);
      }
    };
  }, [socraticSession, latexBlocks, selectedCourse, selectedConcept]);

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
  const courseDisplayName =
    dynamicCourseTabs.find((c) => c.code === selectedCourse)?.name ??
    selectedCourse;

  if (!selectedCourse || preparationStatus?.status !== 'READY') {
    const isPreparing = preparationStatus?.status === 'PREPARING';
    const isFailed = preparationStatus?.status === 'FAILED';

    return (
      <section className="mx-auto flex max-w-xl flex-col items-center justify-center py-12 text-center">
        <div className="w-full space-y-5 rounded-2xl border border-notebook-rule bg-white/90 p-8 shadow-xs">
          <div className="mx-auto flex h-14 w-14 items-center justify-center rounded-2xl bg-sky-50 text-notebook-accent">
            {isFailed ? (
              <AlertCircle className="h-7 w-7 text-red-600" aria-hidden="true" />
            ) : (
              <Loader2 className="h-7 w-7 animate-spin" aria-hidden="true" />
            )}
          </div>

          <div className="space-y-2">
            <h1 className="text-xl font-bold text-notebook-ink">
              {isFailed
                ? `Falha ao preparar ${courseDisplayName}`
                : isPreparing
                  ? `Preparando ${courseDisplayName} (${preparationStatus.percentage}%)`
                  : `Aguardando preparação de ${courseDisplayName || 'disciplina'}`}
            </h1>
            <p className="text-sm text-notebook-graphite">
              {isFailed
                ? 'Não foi possível concluir a geração do conteúdo desta disciplina. Volte para a tela inicial ou reimporte seu histórico.'
                : isPreparing
                  ? preparationStatus.currentStep
                  : 'O caderno só será liberado quando todos os conceitos, videoaulas e listas de exercícios estiverem prontos.'}
            </p>
          </div>

          {isPreparing && (
            <div className="space-y-2 text-left">
              <div className="h-2 w-full overflow-hidden rounded-full bg-sky-100">
                <div
                  className="h-full rounded-full bg-notebook-accent transition-all duration-500"
                  style={{ width: `${preparationStatus.percentage}%` }}
                />
              </div>
              {preparationStatus.steps && preparationStatus.steps.length > 0 && (
                <ul className="max-h-48 space-y-1 overflow-y-auto rounded-lg border border-notebook-rule bg-notebook-paper/60 p-3 text-xs">
                  {preparationStatus.steps.map((step, idx) => (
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
                      <span>
                        {step.status === 'DONE'
                          ? '✓'
                          : step.status === 'IN_PROGRESS'
                            ? '⟳'
                            : '○'}
                      </span>
                      <span>{step.label}</span>
                    </li>
                  ))}
                </ul>
              )}
            </div>
          )}

          <Link
            to="/"
            className="inline-flex items-center justify-center gap-2 rounded-xl bg-notebook-accent px-5 py-2.5 text-sm font-semibold text-white transition-opacity hover:opacity-90"
          >
            ← Voltar aos Cadernos
          </Link>
        </div>
      </section>
    );
  }

  return (
    <section className="space-y-4">
      {/* Cabeçalho limpo específico da disciplina (sem switch de matérias) */}
      <div className="flex flex-wrap items-center justify-between gap-3 border-b border-notebook-rule pb-3">
        <div className="flex flex-wrap items-center gap-3">
          <Link
            to="/"
            className="inline-flex items-center gap-1.5 rounded-lg border border-notebook-rule bg-white/85 px-3 py-1.5 text-xs font-semibold text-notebook-ink hover:bg-notebook-paper"
          >
            ← Voltar aos Cadernos
          </Link>
          <div className="flex items-center gap-2">
            <span className="rounded-md bg-notebook-ink px-2.5 py-1 font-mono text-xs font-bold text-white">
              {selectedCourse}
            </span>
            <h1 className="text-base font-bold text-notebook-ink">
              {dynamicCourseTabs.find((c) => c.code === selectedCourse)?.name ??
                selectedCourse}
            </h1>
          </div>
        </div>

        <div className="flex flex-wrap items-center gap-2">
          <div className="inline-flex rounded-lg border border-notebook-rule bg-white/85 p-0.5 text-xs">
            <button
              type="button"
              onClick={() => {
                setStudyMode('tutor');
                setActiveCycleTab('notes');
              }}
              className={`inline-flex items-center gap-1 rounded-md px-2.5 py-1 font-semibold transition-colors ${
                studyMode === 'tutor'
                  ? 'bg-notebook-accent text-white'
                  : 'text-notebook-ink hover:bg-notebook-paper'
              }`}
            >
              <Sparkles className="h-3.5 w-3.5" aria-hidden="true" />
              Tutor por Voz
            </button>
            <button
              type="button"
              onClick={() => {
                setStudyMode('video');
                setIsVideoVisible(true);
                setActiveCycleTab('notes');
              }}
              className={`inline-flex items-center gap-1 rounded-md px-2.5 py-1 font-semibold transition-colors ${
                studyMode === 'video'
                  ? 'bg-notebook-accent text-white'
                  : 'text-notebook-ink hover:bg-notebook-paper'
              }`}
            >
              <Video className="h-3.5 w-3.5" aria-hidden="true" />
              Aula do Zero
            </button>
          </div>

          <Button
            variant={isFocusMode ? 'primary' : 'secondary'}
            size="sm"
            icon={isFocusMode ? Minimize2 : Maximize2}
            onClick={toggleFocusMode}
            title="Expandir quadro em tela cheia (F11) para uso confortável no tablet com S Pen"
          >
            {isFocusMode ? 'Sair do Foco' : 'Folha Cheia'}
          </Button>

          {studyMode === 'video' && (
            <>
              <Button
                variant="secondary"
                size="sm"
                onClick={() =>
                  setVideoLayout((prev) => (prev === 'side' ? 'top' : 'side'))
                }
              >
                {videoLayout === 'side' ? 'Vídeo no topo' : 'Vídeo ao lado'}
              </Button>
              <Button
                variant="secondary"
                size="sm"
                icon={isVideoVisible ? EyeOff : Eye}
                onClick={() => setIsVideoVisible((prev) => !prev)}
              >
                {isVideoVisible ? 'Ocultar vídeo' : 'Mostrar vídeo'}
              </Button>
            </>
          )}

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

      {/* Workspace Integrado: Índice de Conceitos retrátil (Modo Foco) + Área do Ciclo */}
      <div
        className={`grid grid-cols-1 gap-4 ${
          isFocusMode ? '' : 'lg:grid-cols-[240px_minmax(0,1fr)]'
        }`}
      >
        {/* Índice de Conceitos fixo à esquerda (oculto no Modo Foco para ampliar o quadro no tablet) */}
        {!isFocusMode && (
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
        )}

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

          {activeCycleTab === 'notes' ? (
            <div
              className={`grid grid-cols-1 gap-4 ${
                studyMode === 'video' && isVideoVisible && videoLayout === 'side'
                  ? 'xl:grid-cols-[minmax(0,1fr)_350px]'
                  : ''
              }`}
            >
              {/* Folha Excalidraw (100% da largura no modo Tutor, com Tutor flutuante recolhível dentro do quadro) */}
              <div
                className={`min-w-0 space-y-3 ${
                  studyMode === 'video' && isVideoVisible && videoLayout === 'top'
                    ? 'order-2'
                    : ''
                }`}
              >
                <div
                  className={
                    isFocusMode
                      ? 'fixed inset-0 z-50 bg-notebook-paper p-2'
                      : 'relative'
                  }
                >
                  <NotebookCanvas
                    key={selectedCourse}
                    title={`${selectedCourse} — ${selectedConcept}`}
                    heightClass={
                      isFocusMode
                        ? 'h-[calc(100vh-64px)]'
                        : 'h-[calc(100vh-256px)] min-h-[434px]'
                    }
                    initialSceneJson={sceneJson}
                    extraToolbarAction={
                      isFocusMode ? (
                        <Button
                          variant="primary"
                          size="sm"
                          icon={Minimize2}
                          onClick={toggleFocusMode}
                        >
                          Sair
                        </Button>
                      ) : undefined
                    }
                    onOpenLatex={() => setIsLatexModalOpen(true)}
                    onInsertLatexReady={(fn) => {
                      insertLatexOnCanvasRef.current = fn;
                    }}
                    onExportImageReady={(fn) => {
                      exportCanvasImageRef.current = fn;
                    }}
                    onSceneChange={(nextJson) => {
                      if (nextJson === sceneJsonRef.current) return;
                      sceneJsonRef.current = nextJson;
                      isDirtyRef.current = true;
                      if (nextJson === '{"elements":[]}') {
                        void handleSaveSheet();
                      } else {
                        scheduleAutosave();
                      }
                    }}
                  />

                  {studyMode === 'tutor' && selectedConcept && (
                    <div
                      className="absolute bottom-14 left-3 z-20 max-w-[calc(100%-24px)]"
                      style={{
                        transform: `translate3d(${tutorOffset.x}px, ${tutorOffset.y}px, 0)`,
                      }}
                    >
                      {isTutorExpanded ? (
                        <div
                          className="relative max-w-[92vw] drop-shadow-lg"
                          style={{
                            width: `${tutorSize.width}px`,
                          }}
                        >
                          <div
                            className="mb-1 flex items-center justify-between gap-2 rounded-full border border-notebook-rule bg-white/95 px-2.5 py-1 shadow-xs cursor-grab active:cursor-grabbing touch-none select-none"
                            onPointerDown={(e) => {
                              e.currentTarget.setPointerCapture(e.pointerId);
                              tutorDragRef.current = {
                                startX: e.clientX,
                                startY: e.clientY,
                                originX: tutorOffset.x,
                                originY: tutorOffset.y,
                              };
                            }}
                            onPointerMove={(e) => {
                              if (!tutorDragRef.current) return;
                              setTutorOffset({
                                x:
                                  tutorDragRef.current.originX +
                                  (e.clientX - tutorDragRef.current.startX),
                                y:
                                  tutorDragRef.current.originY +
                                  (e.clientY - tutorDragRef.current.startY),
                              });
                            }}
                            onPointerUp={() => {
                              tutorDragRef.current = null;
                            }}
                            onPointerCancel={() => {
                              tutorDragRef.current = null;
                            }}
                          >
                            <span className="text-[11px] font-semibold text-slate-500">
                              ⠿ Arrastar Tutor
                            </span>
                            <button
                              type="button"
                              onPointerDown={(e) => e.stopPropagation()}
                              onClick={() => setIsTutorExpanded(false)}
                              className="rounded-full px-2 py-0.5 text-[11px] font-semibold text-slate-600 hover:bg-notebook-paper"
                            >
                              Minimizar −
                            </button>
                          </div>
                          <div
                            className="relative"
                            style={{ height: `${tutorSize.height}px` }}
                          >
                            <SocraticVoiceTutorPanel
                              courseCode={selectedCourse}
                              conceptTitle={selectedConcept}
                              heightClass="h-full"
                              savedSession={socraticSession}
                              onSessionChange={(nextSession) => {
                                socraticSessionRef.current = nextSession;
                                setSocraticSession(nextSession);
                                isDirtyRef.current = true;
                                void handleSaveSheet();
                              }}
                              onInsertLatex={handleInsertLatex}
                              onStartExercise={() => setActiveCycleTab('list')}
                              onExportCanvasImage={async () =>
                                (await exportCanvasImageRef.current?.()) ?? null
                              }
                            />
                            <div
                              role="separator"
                              aria-label="Redimensionar Tutor"
                              title="Arraste para redimensionar o Tutor"
                              className="absolute bottom-0 right-0 z-30 flex h-5 w-5 cursor-nwse-resize items-end justify-end p-0.5 text-[10px] text-slate-400 hover:text-notebook-accent touch-none select-none"
                              onPointerDown={(e) => {
                                e.stopPropagation();
                                e.currentTarget.setPointerCapture(e.pointerId);
                                tutorResizeRef.current = {
                                  startX: e.clientX,
                                  startY: e.clientY,
                                  originW: tutorSize.width,
                                  originH: tutorSize.height,
                                };
                              }}
                              onPointerMove={(e) => {
                                if (!tutorResizeRef.current) return;
                                const nextW = Math.min(
                                  680,
                                  Math.max(
                                    280,
                                    tutorResizeRef.current.originW +
                                      (e.clientX - tutorResizeRef.current.startX)
                                  )
                                );
                                const nextH = Math.min(
                                  720,
                                  Math.max(
                                    260,
                                    tutorResizeRef.current.originH +
                                      (e.clientY - tutorResizeRef.current.startY)
                                  )
                                );
                                setTutorSize({ width: nextW, height: nextH });
                              }}
                              onPointerUp={() => {
                                tutorResizeRef.current = null;
                              }}
                              onPointerCancel={() => {
                                tutorResizeRef.current = null;
                              }}
                            >
                              ◢
                            </div>
                          </div>
                        </div>
                      ) : (
                        <button
                          type="button"
                          onClick={() => setIsTutorExpanded(true)}
                          className="inline-flex items-center gap-2 rounded-full border border-notebook-accent/40 bg-white/95 px-4 py-2 text-xs font-bold text-notebook-ink shadow-md hover:bg-sky-50"
                        >
                          <Sparkles
                            className="h-4 w-4 text-notebook-accent"
                            aria-hidden="true"
                          />
                          Tutor Socrático
                        </button>
                      )}
                    </div>
                  )}
                </div>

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

              {/* Painel adaptativo de Videoaula (somente no modo Aula do Zero) */}
              {studyMode === 'video' && isVideoVisible && (
                <aside
                  aria-label="Painel de Videoaula"
                  className={`rounded-xl border border-notebook-rule bg-white/90 p-3 shadow-sm h-fit space-y-3 ${
                    videoLayout === 'top' ? 'order-1 max-w-3xl' : ''
                  }`}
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
