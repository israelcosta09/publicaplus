import { useEffect, useRef, useState, type ChangeEvent, type FormEvent } from 'react';
import { Link } from '@tanstack/react-router';
import { NotebookCanvas } from '@modules/study-notebook/ui/organisms/NotebookCanvas';
import {
  AlertCircle,
  Brain,
  Camera,
  CheckCircle2,
  FileText,
  Plus,
  Send,
  Sparkles,
  Trash2,
  Upload,
  X,
} from 'lucide-react';
import { Button } from '@shared/ui/atoms/Button';
import {
  useCreateGuidedExercise,
  useDeleteGuidedExercise,
  useDiagnoseGuidedExercise,
  useGuidedExercises,
} from '@modules/study-notebook/ui/queries/useGuidedExercises';

interface GuidedExerciseWorkspaceProps {
  courseCode: string;
  conceptTitle: string;
}

export function GuidedExerciseWorkspace({
  courseCode,
  conceptTitle,
}: GuidedExerciseWorkspaceProps) {
  const [newPrompt, setNewPrompt] = useState('');
  const [selectedExerciseId, setSelectedExerciseId] = useState<string | null>(
    null
  );
  const [studentAnswerText, setStudentAnswerText] = useState('');
  const [ocrImageBase64, setOcrImageBase64] = useState<string | null>(null);
  const [uploadedFileName, setUploadedFileName] = useState<string | null>(null);
  const [feedbackMessage, setFeedbackMessage] = useState<string | null>(null);
  const [errorMessage, setErrorMessage] = useState<string | null>(null);
  const canvasExporterRef = useRef<(() => Promise<string | null>) | null>(null);

  const {
    data: exercises = [],
    isLoading,
    isError,
  } = useGuidedExercises(courseCode, conceptTitle);

  const createExerciseMutation = useCreateGuidedExercise();
  const diagnoseExerciseMutation = useDiagnoseGuidedExercise();
  const deleteExerciseMutation = useDeleteGuidedExercise();

  const selectedExercise =
    exercises.find((item) => item.id === selectedExerciseId) ??
    exercises[0] ??
    null;

  useEffect(() => {
    if (selectedExercise) {
      setSelectedExerciseId(selectedExercise.id);
      setStudentAnswerText(selectedExercise.studentAnswerText);
      setOcrImageBase64(selectedExercise.ocrImageBase64);
      setUploadedFileName(null);
    } else {
      setSelectedExerciseId(null);
      setStudentAnswerText('');
      setOcrImageBase64(null);
      setUploadedFileName(null);
    }
  }, [selectedExercise?.id]);

  const handleCreateExercise = async (event: FormEvent) => {
    event.preventDefault();
    const prompt = newPrompt.trim();
    if (!prompt) {
      setErrorMessage('Informe o enunciado do exercício guiado.');
      return;
    }

    setErrorMessage(null);
    setFeedbackMessage(null);

    try {
      const created = await createExerciseMutation.mutateAsync({
        courseCode,
        conceptTitle,
        prompt,
      });
      setNewPrompt('');
      setSelectedExerciseId(created.id);
      setFeedbackMessage('Exercício adicionado à lista guiada.');
    } catch {
      setErrorMessage('Não foi possível criar o exercício. Tente novamente.');
    }
  };

  const handleFileChange = (event: ChangeEvent<HTMLInputElement>) => {
    const file = event.target.files?.[0];
    if (!file) {
      return;
    }

    if (!['image/png', 'image/jpeg'].includes(file.type)) {
      setErrorMessage('Envie uma imagem manuscrita nos formatos PNG ou JPG.');
      return;
    }

    setErrorMessage(null);
    const reader = new FileReader();
    reader.onload = () => {
      if (typeof reader.result === 'string') {
        setOcrImageBase64(reader.result);
        setUploadedFileName(file.name);
      }
    };
    reader.readAsDataURL(file);
  };

  const handleClearImage = () => {
    setOcrImageBase64(null);
    setUploadedFileName(null);
  };

  const handleDiagnose = async () => {
    if (!selectedExercise) {
      return;
    }

    const trimmedText = studentAnswerText.trim();
    if (!trimmedText && !ocrImageBase64) {
      setErrorMessage(
        'Digite sua resolução ou envie uma foto manuscrita para correção diagnóstica.'
      );
      return;
    }

    setErrorMessage(null);
    setFeedbackMessage(null);

    try {
      let resolvedImage = ocrImageBase64 || undefined;
      if (!resolvedImage && canvasExporterRef.current) {
        const exported = await canvasExporterRef.current();
        if (exported) {
          resolvedImage = exported;
        }
      }

      if (!trimmedText && !resolvedImage) {
        setErrorMessage(
          'Desenhe sua resolução no quadro ou escreva seu raciocínio antes de enviar.'
        );
        return;
      }

      await diagnoseExerciseMutation.mutateAsync({
        id: selectedExercise.id,
        payload: {
          studentAnswerText: trimmedText || undefined,
          ocrImageBase64: resolvedImage,
        },
      });
      setFeedbackMessage('Correção diagnóstica OCR concluída com sucesso.');
    } catch {
      setErrorMessage(
        'Não foi possível processar a correção diagnóstica. Tente novamente.'
      );
    }
  };

  const handleDeleteExercise = async (id: string) => {
    setErrorMessage(null);
    setFeedbackMessage(null);

    try {
      await deleteExerciseMutation.mutateAsync(id);
      if (selectedExerciseId === id) {
        setSelectedExerciseId(null);
      }
      setFeedbackMessage('Exercício removido da lista guiada.');
    } catch {
      setErrorMessage('Não foi possível remover o exercício.');
    }
  };

  return (
    <div className="space-y-4">
      {/* Cabeçalho e criação de exercício guiado */}
      <div className="rounded-xl border border-notebook-rule bg-white/90 p-4 shadow-sm">
        <div className="mb-3 flex flex-wrap items-center justify-between gap-2">
          <div>
            <h3 className="text-sm font-semibold text-notebook-ink">
              Lista Guiada &amp; Correção Diagnóstica OCR
            </h3>
            <p className="text-xs text-slate-600">
              Conceito ativo: <strong>{conceptTitle}</strong> ({courseCode})
            </p>
          </div>
          <span className="rounded-md bg-notebook-paper px-2.5 py-1 text-xs font-medium text-notebook-ink">
            {exercises.length}{' '}
            {exercises.length === 1 ? 'exercício' : 'exercícios'}
          </span>
        </div>

        <form onSubmit={handleCreateExercise} className="flex flex-col gap-2 sm:flex-row">
          <label htmlFor="guided-exercise-statement" className="sr-only">
            Enunciado do exercício guiado
          </label>
          <input
            id="guided-exercise-statement"
            type="text"
            value={newPrompt}
            onChange={(event) => setNewPrompt(event.target.value)}
            placeholder="Digite o enunciado de um exercício guiado para este conceito..."
            className="flex-1 rounded-lg border border-notebook-rule bg-white px-3 py-2 text-sm text-notebook-ink focus:border-notebook-accent focus:outline-none"
          />
          <Button
            type="submit"
            variant="primary"
            size="sm"
            icon={Plus}
            disabled={createExerciseMutation.isPending}
          >
            {createExerciseMutation.isPending
              ? 'Adicionando...'
              : 'Adicionar exercício'}
          </Button>
        </form>
      </div>

      {feedbackMessage && (
        <div
          role="status"
          className="rounded-lg border border-emerald-200 bg-emerald-50 px-3 py-2 text-sm font-medium text-emerald-800"
        >
          {feedbackMessage}
        </div>
      )}

      {errorMessage && (
        <div
          role="alert"
          className="rounded-lg border border-red-200 bg-red-50 px-3 py-2 text-sm font-medium text-red-700"
        >
          {errorMessage}
        </div>
      )}

      <div className="grid grid-cols-1 gap-4 xl:grid-cols-[320px_1fr]">
        {/* Lista de exercícios do conceito */}
        <div className="rounded-xl border border-notebook-rule bg-white/90 p-3 shadow-sm h-fit space-y-2">
          <div className="flex items-center gap-2 border-b border-notebook-rule pb-2">
            <FileText
              className="h-4 w-4 text-notebook-accent"
              aria-hidden="true"
            />
            <h4 className="text-xs font-semibold uppercase tracking-wide text-slate-600">
              Exercícios do Conceito
            </h4>
          </div>

          {isLoading ? (
            <p className="py-4 text-center text-xs text-slate-500">
              Carregando exercícios guiados...
            </p>
          ) : isError ? (
            <p className="py-4 text-center text-xs text-red-600">
              Erro ao carregar a lista guiada.
            </p>
          ) : exercises.length === 0 ? (
            <p className="py-4 text-center text-xs text-slate-500">
              Nenhum exercício cadastrado para este conceito. Adicione o primeiro
              acima.
            </p>
          ) : (
            <ul className="space-y-2">
              {exercises.map((exercise, index) => {
                const isSelected = selectedExercise?.id === exercise.id;
                return (
                  <li
                    key={exercise.id}
                    className={`rounded-lg border p-2.5 transition-colors ${
                      isSelected
                        ? 'border-notebook-accent bg-notebook-accent/10'
                        : 'border-notebook-rule bg-notebook-paper/40 hover:bg-slate-50'
                    }`}
                  >
                    <div className="flex items-start justify-between gap-2">
                      <button
                        type="button"
                        onClick={() => setSelectedExerciseId(exercise.id)}
                        className="flex-1 text-left"
                      >
                        <div className="mb-1 flex items-center justify-between gap-2">
                          <span className="text-[11px] font-semibold uppercase text-slate-500">
                            Exercício {index + 1}
                          </span>
                          {exercise.renderStatusBadge()}
                        </div>
                        <p className="line-clamp-3 text-xs font-medium text-notebook-ink">
                          {exercise.prompt}
                        </p>
                      </button>

                      <button
                        type="button"
                        onClick={() => handleDeleteExercise(exercise.id)}
                        disabled={deleteExerciseMutation.isPending}
                        aria-label={`Remover exercício ${index + 1}`}
                        className="rounded p-1 text-slate-400 hover:bg-white hover:text-red-600"
                      >
                        <Trash2 className="h-3.5 w-3.5" aria-hidden="true" />
                      </button>
                    </div>
                  </li>
                );
              })}
            </ul>
          )}
        </div>

        {/* Área de resolução escrita / upload manuscrito OCR + feedback diagnóstico */}
        <div className="rounded-xl border border-notebook-rule bg-white/90 p-4 shadow-sm space-y-4">
          {!selectedExercise ? (
            <div className="py-10 text-center">
              <Sparkles
                className="mx-auto h-8 w-8 text-slate-400"
                aria-hidden="true"
              />
              <p className="mt-2 text-sm font-medium text-notebook-ink">
                Selecione ou crie um exercício guiado
              </p>
              <p className="mt-1 text-xs text-slate-500">
                Envie sua resolução por escrito ou uma foto manuscrita para
                receber correção diagnóstica.
              </p>
            </div>
          ) : (
            <>
              <div className="flex flex-wrap items-start justify-between gap-2 border-b border-notebook-rule pb-3">
                <div>
                  <span className="text-xs font-semibold uppercase tracking-wide text-slate-500">
                    Enunciado selecionado
                  </span>
                  <p className="mt-1 text-sm font-semibold text-notebook-ink">
                    {selectedExercise.prompt}
                  </p>
                </div>
                {selectedExercise.renderStatusBadge()}
              </div>

              {/* Resolução direta no Quadro (S Pen / Excalidraw) */}
              <div className="space-y-2">
                <NotebookCanvas
                  key={`exercise-canvas-${selectedExercise.id}`}
                  title="Resolução no Quadro — S Pen"
                  heightClass="h-[340px]"
                  onExportImageReady={(exporter) => {
                    canvasExporterRef.current = exporter;
                  }}
                />
              </div>

              {/* Resolução por escrito (opcional) */}
              <div className="space-y-1.5">
                <label
                  htmlFor="guided-exercise-resolution"
                  className="block text-xs font-semibold text-slate-700"
                >
                  Observações ou resolução em texto (opcional)
                </label>
                <textarea
                  id="guided-exercise-resolution"
                  rows={2}
                  value={studentAnswerText}
                  onChange={(event) => setStudentAnswerText(event.target.value)}
                  placeholder="Opcional: adicione passos em texto ou conclusão..."
                  className="w-full rounded-lg border border-notebook-rule bg-notebook-paper/40 p-2.5 text-sm text-notebook-ink focus:border-notebook-accent focus:outline-none"
                />
              </div>

              {/* Upload alternativo de foto manuscrita (recolhido) */}
              <details className="rounded-lg border border-notebook-rule/70 bg-notebook-paper/30 p-2">
                <summary className="cursor-pointer text-xs font-medium text-slate-600 hover:text-notebook-ink">
                  Ou anexar foto externa da resolução (PNG/JPG)
                </summary>
                <div className="mt-2 space-y-2">
                <div className="flex flex-wrap items-center justify-between gap-2">
                  <span className="flex items-center gap-1.5 text-xs font-semibold text-slate-700">
                    <Camera className="h-4 w-4 text-notebook-accent" aria-hidden="true" />
                    Foto da resolução manuscrita (PNG ou JPG para OCR)
                  </span>

                  <label className="inline-flex cursor-pointer items-center gap-1.5 rounded-lg border border-notebook-rule bg-white px-3 py-1.5 text-xs font-medium text-notebook-ink hover:bg-slate-50">
                    <Upload className="h-3.5 w-3.5" aria-hidden="true" />
                    Selecionar imagem
                    <input
                      type="file"
                      accept="image/png,image/jpeg"
                      onChange={handleFileChange}
                      className="sr-only"
                    />
                  </label>
                </div>

                {ocrImageBase64 && (
                  <div className="relative rounded-lg border border-notebook-rule bg-notebook-paper/50 p-2">
                    <div className="mb-1.5 flex items-center justify-between">
                      <span className="text-xs font-medium text-slate-600">
                        {uploadedFileName ?? 'Imagem manuscrita anexada'}
                      </span>
                      <button
                        type="button"
                        onClick={handleClearImage}
                        aria-label="Remover imagem manuscrita"
                        className="rounded p-1 text-slate-500 hover:bg-white hover:text-red-600"
                      >
                        <X className="h-3.5 w-3.5" aria-hidden="true" />
                      </button>
                    </div>
                    <img
                      src={ocrImageBase64}
                      alt="Pré-visualização da resolução manuscrita"
                      className="max-h-56 w-auto rounded border border-notebook-rule object-contain"
                    />
                  </div>
                )}
                </div>
              </details>

              <div className="flex justify-end">
                <Button
                  type="button"
                  variant="primary"
                  size="sm"
                  icon={Send}
                  disabled={diagnoseExerciseMutation.isPending}
                  onClick={handleDiagnose}
                >
                  {diagnoseExerciseMutation.isPending
                    ? 'Analisando resolução...'
                    : 'Enviar resolução do quadro para Correção OCR'}
                </Button>
              </div>

              {/* Feedback Diagnóstico Estruturado */}
              {selectedExercise.diagnosticFeedback && (
                <div className="space-y-3 rounded-xl border border-notebook-rule bg-notebook-paper/70 p-4">
                  <div className="flex flex-wrap items-center justify-between gap-2 border-b border-notebook-rule pb-2">
                    <div className="flex items-center gap-2">
                      <Sparkles
                        className="h-4 w-4 text-notebook-accent"
                        aria-hidden="true"
                      />
                      <h4 className="text-sm font-semibold text-notebook-ink">
                        Feedback Diagnóstico
                      </h4>
                    </div>
                    {selectedExercise.renderStatusBadge()}
                  </div>

                  <p className="text-sm text-notebook-ink">
                    {selectedExercise.diagnosticFeedback.summary}
                  </p>

                  {selectedExercise.diagnosticFeedback.ocrTranscript && (
                    <div className="rounded-lg border border-notebook-rule bg-white/80 p-3">
                      <h5 className="text-xs font-semibold uppercase tracking-wide text-slate-500">
                        Transcrição OCR reconhecida
                      </h5>
                      <p className="mt-1 whitespace-pre-wrap font-mono text-xs text-notebook-ink">
                        {selectedExercise.diagnosticFeedback.ocrTranscript}
                      </p>
                    </div>
                  )}

                  {selectedExercise.diagnosticFeedback.strengths.length > 0 && (
                    <div className="space-y-1">
                      <h5 className="flex items-center gap-1.5 text-xs font-semibold text-emerald-800">
                        <CheckCircle2 className="h-3.5 w-3.5" aria-hidden="true" />
                        Pontos fortes
                      </h5>
                      <ul className="list-disc space-y-1 pl-5 text-xs text-slate-700">
                        {selectedExercise.diagnosticFeedback.strengths.map(
                          (item, idx) => (
                            <li key={`strength-${idx}`}>{item}</li>
                          )
                        )}
                      </ul>
                    </div>
                  )}

                  {selectedExercise.diagnosticFeedback.gaps.length > 0 && (
                    <div className="space-y-1">
                      <h5 className="flex items-center gap-1.5 text-xs font-semibold text-amber-800">
                        <AlertCircle className="h-3.5 w-3.5" aria-hidden="true" />
                        Lacunas conceituais identificadas
                      </h5>
                      <ul className="list-disc space-y-1 pl-5 text-xs text-slate-700">
                        {selectedExercise.diagnosticFeedback.gaps.map(
                          (item, idx) => (
                            <li key={`gap-${idx}`}>{item}</li>
                          )
                        )}
                      </ul>
                    </div>
                  )}

                  {selectedExercise.diagnosticFeedback.nextStep && (
                    <div className="rounded-lg border border-notebook-accent/30 bg-notebook-accent/10 p-3">
                      <h5 className="text-xs font-semibold text-notebook-accent">
                        Próximo passo recomendado
                      </h5>
                      <p className="mt-1 text-xs text-notebook-ink">
                        {selectedExercise.diagnosticFeedback.nextStep}
                      </p>
                    </div>
                  )}

                  {(selectedExercise.diagnosticFeedback.gaps.length > 0 ||
                    selectedExercise.masteryStatus === 'PARTIAL') && (
                    <div className="pt-1">
                      <Link
                        to="/feynman"
                        className="inline-flex items-center gap-2 rounded-lg bg-notebook-accent px-3.5 py-2 text-xs font-semibold text-white transition-opacity hover:opacity-90"
                      >
                        <Brain className="h-4 w-4" aria-hidden="true" />
                        <span>Validar conceito no Método Feynman →</span>
                      </Link>
                    </div>
                  )}
                </div>
              )}
            </>
          )}
        </div>
      </div>
    </div>
  );
}
