import { useEffect, useMemo, useState } from 'react';
import { useNavigate } from '@tanstack/react-router';
import { useQueryClient } from '@tanstack/react-query';
import { coursePreparationGateway } from '@modules/study-notebook/gateways/coursePreparationGateway';
import { httpClient } from '@shared/api/httpClient';
import { useDegreePlan } from '@modules/degree-planning/ui/queries/useDegreePlan';
import { useCatalogCourses } from '@modules/curriculum-catalog/ui/queries/useCatalogCourses';
import type { OfferedQuarter } from '@modules/curriculum-catalog/entities/CatalogCourse';
import {
  ArrowRight,
  BookPlus,
  CheckCircle2,
  FileUp,
  Loader2,
  Plus,
  Search,
  Sparkles,
  Trash2,
} from 'lucide-react';
import { Button } from '@shared/ui/atoms/Button';
import type {
  CuratedConcept,
  SyllabusSource,
} from '@modules/course-curation/entities/CuratedCourse';
import {
  useCreateCuratedCourse,
  useSuggestConcepts,
} from '@modules/course-curation/ui/queries/useCuratedCourses';

interface CourseOption {
  code: string;
  name: string;
}

const AVAILABLE_COURSES: CourseOption[] = [
  { code: 'BCN0407-15', name: 'Funções de Várias Variáveis' },
  { code: 'BCN0404-15', name: 'Geometria Analítica' },
  { code: 'BCJ0204-15', name: 'Fenômenos Mecânicos' },
  { code: 'AL', name: 'Álgebra Linear' },
];

export function NewCoursePage() {
  const navigate = useNavigate();
  const queryClient = useQueryClient();
  const { data: degreePlan } = useDegreePlan();

  const quarter = degreePlan?.currentQuarter || '2027.1';
  const quarterNumber = (Number(quarter.split('.')[1]) || 1) as OfferedQuarter;

  const { data: catalogCourses = [], isLoading: isLoadingCatalog } =
    useCatalogCourses();

  const availableCourses = useMemo<CourseOption[]>(() => {
    if (isLoadingCatalog) return [];
    const completedCodes = new Set(
      (degreePlan?.completedCourses() ?? []).map((c) =>
        c.courseCode.toUpperCase()
      )
    );
    const fromCatalog = catalogCourses
      .filter((c) => {
        if (completedCodes.has(c.code.toUpperCase())) return false;
        if (quarterNumber === 1) return c.offeredQ1;
        if (quarterNumber === 2) return c.offeredQ2;
        return c.offeredQ3;
      })
      .map((c) => ({ code: c.code, name: c.name }));

    return fromCatalog.length > 0 ? fromCatalog : AVAILABLE_COURSES;
  }, [catalogCourses, degreePlan, quarterNumber, isLoadingCatalog]);

  const [searchTerm, setSearchTerm] = useState('');
  const [selectedCourse, setSelectedCourse] = useState<CourseOption>(
    AVAILABLE_COURSES[0]
  );

  useEffect(() => {
    if (
      availableCourses.length > 0 &&
      !availableCourses.some((c) => c.code === selectedCourse.code)
    ) {
      setSelectedCourse(availableCourses[0]);
    }
  }, [availableCourses, selectedCourse.code]);

  const [syllabusSource, setSyllabusSource] =
    useState<SyllabusSource>('AI');
  const [syllabusFileName, setSyllabusFileName] = useState<string | null>(null);
  const [syllabusFile, setSyllabusFile] = useState<File | null>(null);
  const [syllabusFiles, setSyllabusFiles] = useState<File[]>([]);
  const [syllabusImageBase64, setSyllabusImageBase64] = useState<string | null>(
    null
  );
  const [syllabusImageMime, setSyllabusImageMime] = useState<string | null>(
    null
  );
  const [isExtractingImage, setIsExtractingImage] = useState(false);
  const [syllabusText, setSyllabusText] = useState('');
  const [concepts, setConcepts] = useState<CuratedConcept[]>([]);
  const [newConceptTitle, setNewConceptTitle] = useState('');
  const [feedbackError, setFeedbackError] = useState<string | null>(null);

  const suggestMutation = useSuggestConcepts();
  const createMutation = useCreateCuratedCourse();

  const filteredCourses = useMemo(() => {
    const normalized = searchTerm.trim().toLowerCase();
    if (!normalized) return availableCourses;
    return availableCourses.filter(
      (course) =>
        course.code.toLowerCase().includes(normalized) ||
        course.name.toLowerCase().includes(normalized)
    );
  }, [searchTerm, availableCourses]);

  const handleSyllabusFileChange = (
    event: React.ChangeEvent<HTMLInputElement>
  ) => {
    const files = Array.from(event.target.files ?? []);
    if (files.length === 0) {
      setSyllabusFileName(null);
      setSyllabusFile(null);
      setSyllabusFiles([]);
      setSyllabusImageBase64(null);
      setSyllabusImageMime(null);
      return;
    }
    setSyllabusFileName(files.map((f) => f.name).join(', '));
    setSyllabusFiles(files);

    const imageFile = files.find((f) => f.type.startsWith('image/'));
    if (imageFile) {
      setSyllabusFile(null);
      setSyllabusImageMime(imageFile.type || 'image/png');
      const reader = new FileReader();
      reader.onload = () => {
        if (typeof reader.result === 'string') {
          setSyllabusImageBase64(reader.result);
        }
      };
      reader.readAsDataURL(imageFile);
      return;
    }

    setSyllabusImageBase64(null);
    setSyllabusImageMime(null);
    setSyllabusFile(files[0]);

    const txtFiles = files.filter(
      (f) => f.type === 'text/plain' || f.name.toLowerCase().endsWith('.txt')
    );
    if (txtFiles.length > 0) {
      void Promise.all(txtFiles.map((f) => f.text())).then((contents) => {
        setSyllabusText(contents.join('\n\n---\n\n'));
      });
    } else if (files.length > 1) {
      setSyllabusText((prev) =>
        prev.trim()
          ? prev
          : `Arquivos anexados (${files.length}): ${files.map((f) => f.name).join(', ')}`
      );
    }
  };

  const handleSuggestConcepts = async () => {
    setFeedbackError(null);

    if (syllabusSource === 'PDF' && syllabusImageBase64) {
      setIsExtractingImage(true);
      try {
        const res = await httpClient.post<
          { concepts: Array<{ title: string }> },
          {
            sourceText?: string;
            subjectHint: string;
            maxConcepts: number;
            imageBase64: string;
            imageMimeType: string;
          }
        >('/ai/concepts/extractions', {
          sourceText: syllabusText.trim() || undefined,
          subjectHint: `${selectedCourse.code} - ${selectedCourse.name}`,
          maxConcepts: 8,
          imageBase64: syllabusImageBase64,
          imageMimeType: syllabusImageMime ?? 'image/png',
        });

        const extracted = (res.concepts ?? [])
          .map((c) => c.title?.trim())
          .filter((t): t is string => Boolean(t));

        if (extracted.length > 0) {
          setConcepts(
            extracted.map((title, index) => ({
              title,
              orderIndex: index + 1,
              confirmed: true,
            }))
          );
        } else {
          setFeedbackError(
            'Não foi possível identificar conceitos na imagem enviada.'
          );
        }
      } catch {
        setFeedbackError(
          'Não foi possível analisar a imagem da lista com a IA. Tente novamente.'
        );
      } finally {
        setIsExtractingImage(false);
      }
      return;
    }

    suggestMutation.mutate(
      {
        courseCode: selectedCourse.code,
        courseName: selectedCourse.name,
        syllabusText:
          syllabusSource === 'PDF' && syllabusText.trim().length > 0
            ? syllabusText
            : undefined,
        syllabusFile: syllabusSource === 'PDF' ? syllabusFile : null,
        syllabusFiles: syllabusSource === 'PDF' ? syllabusFiles : undefined,
      },
      {
        onSuccess: (suggested) => {
          setConcepts(
            suggested.map((title, index) => ({
              title,
              orderIndex: index + 1,
              confirmed: true,
            }))
          );
        },
        onError: () => {
          setFeedbackError(
            'Não foi possível gerar os conceitos sugeridos. Tente novamente.'
          );
        },
      }
    );
  };

  const handleUpdateConceptTitle = (index: number, title: string) => {
    setConcepts((prev) =>
      prev.map((concept, idx) =>
        idx === index ? { ...concept, title } : concept
      )
    );
  };

  const handleRemoveConcept = (index: number) => {
    setConcepts((prev) =>
      prev
        .filter((_, idx) => idx !== index)
        .map((concept, idx) => ({ ...concept, orderIndex: idx + 1 }))
    );
  };

  const handleAddConcept = () => {
    const trimmed = newConceptTitle.trim();
    if (!trimmed) return;
    setConcepts((prev) => [
      ...prev,
      {
        title: trimmed,
        orderIndex: prev.length + 1,
        confirmed: true,
      },
    ]);
    setNewConceptTitle('');
  };

  const handleConfirmCreate = () => {
    const validConcepts = concepts
      .map((concept) => ({ ...concept, title: concept.title.trim() }))
      .filter((concept) => concept.title.length > 0)
      .map((concept, index) => ({
        ...concept,
        orderIndex: index + 1,
        confirmed: true,
      }));

    if (validConcepts.length === 0) {
      setFeedbackError(
        'Adicione ou gere ao menos um conceito antes de criar o caderno.'
      );
      return;
    }

    setFeedbackError(null);
    createMutation.mutate(
      {
        courseCode: selectedCourse.code,
        courseName: selectedCourse.name,
        quarter,
        syllabusSource,
        concepts: validConcepts,
      },
      {
        onSuccess: async () => {
          const conceptTitles = validConcepts.map((c) => c.title);
          const docFiles = syllabusFiles.filter(
            (f) =>
              f.name.toLowerCase().endsWith('.pdf') ||
              f.name.toLowerCase().endsWith('.txt')
          );
          try {
            const prepStatus =
              syllabusSource === 'PDF' && docFiles.length > 0
                ? await coursePreparationGateway.startPreparationWithFiles(
                    selectedCourse.code,
                    conceptTitles,
                    docFiles
                  )
                : await coursePreparationGateway.startPreparation(
                    selectedCourse.code,
                    conceptTitles,
                    true,
                    syllabusSource === 'PDF' && syllabusText.trim().length > 0
                      ? syllabusText.trim()
                      : undefined
                  );
            queryClient.setQueryData(
              ['course-preparation', selectedCourse.code],
              prepStatus
            );
          } catch {
            // fallback to invalidating cache so Home re-fetches
          }
          await queryClient.invalidateQueries({
            queryKey: ['course-preparation', selectedCourse.code],
          });
          navigate({ to: '/' });
        },
        onError: () => {
          setFeedbackError(
            'Não foi possível salvar a nova matéria. Verifique sua conexão e tente novamente.'
          );
        },
      }
    );
  };

  return (
    <section className="space-y-6">
      <header className="flex flex-wrap items-center justify-between gap-4 border-b border-notebook-rule/80 pb-4">
        <div className="flex items-center gap-3">
          <BookPlus
            className="h-6 w-6 text-notebook-accent shrink-0"
            aria-hidden="true"
          />
          <div>
            <h1 className="text-2xl font-bold text-notebook-ink">
              Nova Matéria
            </h1>
            <p className="text-sm text-notebook-graphite">
              Selecione a disciplina, escolha a origem da ementa e confirme a
              divisão de conceitos para montar seu caderno.
            </p>
          </div>
        </div>
      </header>

      {feedbackError && (
        <div
          role="alert"
          className="rounded-lg border border-red-200 bg-red-50 px-4 py-3 text-sm text-red-700"
        >
          {feedbackError}
        </div>
      )}

      <div className="grid grid-cols-1 gap-6 lg:grid-cols-2">
        {/* Left column: Course selection & syllabus source */}
        <div className="space-y-6">
          <div className="rounded-xl border border-notebook-rule bg-white/85 p-5 shadow-sm space-y-4">
            <div className="flex items-center justify-between gap-3">
              <h2 className="text-base font-semibold text-notebook-ink">
                1. Selecionar Disciplina
              </h2>
              <span className="rounded-md border border-notebook-rule bg-notebook-paper px-2.5 py-1 text-xs font-semibold text-notebook-ink">
                Quadrimestre {quarter}
              </span>
            </div>

            <div className="relative">
              <Search
                className="pointer-events-none absolute left-3 top-1/2 h-4 w-4 -translate-y-1/2 text-slate-400"
                aria-hidden="true"
              />
              <input
                type="text"
                value={searchTerm}
                onChange={(event) => setSearchTerm(event.target.value)}
                placeholder="Buscar por código ou nome da disciplina..."
                className="w-full rounded-lg border border-slate-300 bg-white py-2 pl-9 pr-3 text-sm text-notebook-ink placeholder:text-slate-400 focus:border-notebook-accent focus:outline-none focus:ring-2 focus:ring-notebook-accent/20"
              />
            </div>

            {isLoadingCatalog ? (
              <div className="flex items-center justify-center gap-2 py-8 text-xs text-slate-500">
                <Loader2 className="h-4 w-4 animate-spin text-notebook-accent" aria-hidden="true" />
                Carregando disciplinas ofertadas de {quarter}...
              </div>
            ) : (
            <ul
              className="max-h-72 space-y-2 overflow-y-auto pr-1"
              role="listbox"
              aria-label="Disciplinas"
            >
              {filteredCourses.map((course) => {
                const isSelected = selectedCourse.code === course.code;
                return (
                  <li key={course.code}>
                    <button
                      type="button"
                      role="option"
                      aria-selected={isSelected}
                      onClick={() => setSelectedCourse(course)}
                      className={`flex w-full items-center justify-between rounded-lg border px-3.5 py-2.5 text-left text-sm transition-colors ${
                        isSelected
                          ? 'border-notebook-accent bg-blue-50/80 text-notebook-ink font-medium'
                          : 'border-slate-200 bg-white text-notebook-ink hover:bg-slate-50'
                      }`}
                    >
                      <span>
                        <span className="font-semibold">{course.code}</span>
                        {' — '}
                        {course.name}
                      </span>
                      {isSelected && (
                        <CheckCircle2
                          className="h-4 w-4 shrink-0 text-notebook-accent"
                          aria-hidden="true"
                        />
                      )}
                    </button>
                  </li>
                );
              })}
              {filteredCourses.length === 0 && (
                <li className="rounded-lg border border-dashed border-slate-300 px-3 py-4 text-center text-xs text-notebook-graphite">
                  Nenhuma disciplina encontrada para "{searchTerm}".
                </li>
              )}
            </ul>
            )}
          </div>

          <div className="rounded-xl border border-notebook-rule bg-white/85 p-5 shadow-sm space-y-4">
            <h2 className="text-base font-semibold text-notebook-ink">
              2. Origem da Ementa
            </h2>

            <div className="space-y-2.5">
              <label
                className={`flex cursor-pointer items-start gap-3 rounded-lg border p-3.5 transition-colors ${
                  syllabusSource === 'AI'
                    ? 'border-notebook-accent bg-blue-50/70'
                    : 'border-slate-200 bg-white hover:bg-slate-50'
                }`}
              >
                <input
                  type="radio"
                  name="syllabusSource"
                  value="AI"
                  checked={syllabusSource === 'AI'}
                  onChange={() => setSyllabusSource('AI')}
                  className="mt-1 accent-notebook-accent"
                />
                <div className="space-y-0.5">
                  <div className="flex items-center gap-1.5 text-sm font-medium text-notebook-ink">
                    <Sparkles
                      className="h-4 w-4 text-notebook-accent"
                      aria-hidden="true"
                    />
                    <span>Busca automática por IA (Ementa Oficial UFABC)</span>
                  </div>
                  <p className="text-xs text-notebook-graphite">
                    Gera automaticamente os tópicos principais com base na
                    ementa oficial da disciplina.
                  </p>
                </div>
              </label>

              <label
                className={`flex cursor-pointer items-start gap-3 rounded-lg border p-3.5 transition-colors ${
                  syllabusSource === 'PDF'
                    ? 'border-notebook-accent bg-blue-50/70'
                    : 'border-slate-200 bg-white hover:bg-slate-50'
                }`}
              >
                <input
                  type="radio"
                  name="syllabusSource"
                  value="PDF"
                  checked={syllabusSource === 'PDF'}
                  onChange={() => setSyllabusSource('PDF')}
                  className="mt-1 accent-notebook-accent"
                />
                <div className="space-y-0.5">
                  <div className="flex items-center gap-1.5 text-sm font-medium text-notebook-ink">
                    <FileUp
                      className="h-4 w-4 text-purple-600"
                      aria-hidden="true"
                    />
                    <span>Enviar Plano de Ensino e/ou Lista de Exercícios (PDF)</span>
                  </div>
                  <p className="text-xs text-notebook-graphite">
                    A IA lê o plano de ensino e/ou as listas de exercícios da
                    matéria e divide os conteúdos exatamente conforme o que será
                    cobrado, na ordem de aprendizagem.
                  </p>
                </div>
              </label>
            </div>

            {syllabusSource === 'PDF' && (
              <div className="space-y-3 rounded-lg border border-dashed border-purple-300 bg-purple-50/40 p-3.5">
                <div className="space-y-1.5">
                  <label
                    htmlFor="syllabus-file-upload"
                    className="block text-xs font-medium text-notebook-ink"
                  >
                    Arquivos do Plano de Ensino, Listas ou Prints do Moodle (PDF, TXT ou Imagens PNG/JPG)
                  </label>
                  <input
                    id="syllabus-file-upload"
                    type="file"
                    multiple
                    accept=".pdf,.txt,.png,.jpg,.jpeg,.webp,application/pdf,text/plain,image/*"
                    onChange={handleSyllabusFileChange}
                    className="block w-full text-xs text-notebook-graphite file:mr-3 file:rounded-md file:border-0 file:bg-purple-100 file:px-3 file:py-1.5 file:text-xs file:font-medium file:text-purple-800 hover:file:bg-purple-200"
                  />
                  {syllabusFileName && (
                    <p className="text-xs text-purple-800">
                      Selecionados: <strong>{syllabusFileName}</strong>
                    </p>
                  )}
                </div>

                <div className="space-y-1.5">
                  <label
                    htmlFor="syllabus-text-input"
                    className="block text-xs font-medium text-notebook-ink"
                  >
                    Ou cole o texto da ementa / tópicos
                  </label>
                  <textarea
                    id="syllabus-text-input"
                    rows={4}
                    value={syllabusText}
                    onChange={(event) => setSyllabusText(event.target.value)}
                    placeholder="Cole aqui o conteúdo programático do plano de ensino..."
                    className="w-full rounded-lg border border-slate-300 bg-white px-3 py-2 text-xs text-notebook-ink placeholder:text-slate-400 focus:border-notebook-accent focus:outline-none focus:ring-2 focus:ring-notebook-accent/20"
                  />
                </div>
              </div>
            )}

            <Button
              variant="primary"
              className="w-full"
              icon={suggestMutation.isPending || isExtractingImage ? Loader2 : Sparkles}
              disabled={suggestMutation.isPending || isExtractingImage}
              onClick={() => void handleSuggestConcepts()}
            >
              {suggestMutation.isPending || isExtractingImage
                ? 'Analisando com IA...'
                : 'Gerar Conceitos Sugeridos'}
            </Button>
          </div>
        </div>

        {/* Right column: Concept division confirmation */}
        <div className="flex flex-col justify-between rounded-xl border border-notebook-rule bg-white/85 p-5 shadow-sm space-y-5">
          <div className="space-y-4">
            <div className="flex items-center justify-between gap-2">
              <h2 className="text-base font-semibold text-notebook-ink">
                3. Confirmar Divisão de Conceitos
              </h2>
              <span className="text-xs font-medium text-notebook-graphite">
                {concepts.length}{' '}
                {concepts.length === 1 ? 'conceito' : 'conceitos'}
              </span>
            </div>

            {concepts.length === 0 ? (
              <div className="rounded-lg border border-dashed border-notebook-rule bg-notebook-paper/60 px-4 py-8 text-center text-sm text-notebook-graphite">
                Clique em <strong>Gerar Conceitos Sugeridos</strong> ou adicione
                conceitos manualmente abaixo para organizar o caderno de{' '}
                <strong>
                  {selectedCourse.code} — {selectedCourse.name}
                </strong>
                .
              </div>
            ) : (
              <ol className="space-y-2.5">
                {concepts.map((concept, index) => (
                  <li
                    key={`${concept.orderIndex}-${index}`}
                    className="flex items-center gap-2 rounded-lg border border-slate-200 bg-white px-3 py-2"
                  >
                    <span className="flex h-6 w-6 shrink-0 items-center justify-center rounded-full bg-blue-50 text-xs font-semibold text-notebook-accent">
                      {index + 1}
                    </span>
                    <input
                      type="text"
                      aria-label={`Conceito ${index + 1}`}
                      value={concept.title}
                      onChange={(event) =>
                        handleUpdateConceptTitle(index, event.target.value)
                      }
                      className="flex-1 bg-transparent text-sm text-notebook-ink focus:outline-none"
                    />
                    <button
                      type="button"
                      onClick={() => handleRemoveConcept(index)}
                      aria-label={`Excluir conceito ${concept.title || index + 1}`}
                      className="rounded-md p-1.5 text-slate-400 transition-colors hover:bg-red-50 hover:text-red-600"
                    >
                      <Trash2 className="h-4 w-4" aria-hidden="true" />
                    </button>
                  </li>
                ))}
              </ol>
            )}

            <div className="flex items-center gap-2 pt-1">
              <input
                type="text"
                value={newConceptTitle}
                onChange={(event) => setNewConceptTitle(event.target.value)}
                onKeyDown={(event) => {
                  if (event.key === 'Enter') {
                    event.preventDefault();
                    handleAddConcept();
                  }
                }}
                placeholder="Digite o título de um novo conceito..."
                className="flex-1 rounded-lg border border-slate-300 bg-white px-3 py-2 text-sm text-notebook-ink placeholder:text-slate-400 focus:border-notebook-accent focus:outline-none focus:ring-2 focus:ring-notebook-accent/20"
              />
              <Button
                variant="secondary"
                size="md"
                icon={Plus}
                onClick={handleAddConcept}
                disabled={newConceptTitle.trim().length === 0}
              >
                + Adicionar conceito
              </Button>
            </div>
          </div>

          <div className="flex flex-wrap items-center justify-end gap-3 border-t border-notebook-rule/70 pt-4">
            <Button
              variant="secondary"
              onClick={() => navigate({ to: '/notebook' })}
              disabled={createMutation.isPending}
            >
              Cancelar
            </Button>
            <Button
              variant="primary"
              onClick={handleConfirmCreate}
              disabled={createMutation.isPending || concepts.length === 0}
            >
              <span>
                {createMutation.isPending
                  ? 'Criando Caderno...'
                  : 'Confirmar e Criar Caderno →'}
              </span>
              <ArrowRight className="h-4 w-4 shrink-0" aria-hidden="true" />
            </Button>
          </div>
        </div>
      </div>
    </section>
  );
}
