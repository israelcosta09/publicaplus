import { useEffect, useRef, useState, type ChangeEvent } from 'react';
import { Link } from '@tanstack/react-router';
import { NotebookCanvas } from '@modules/study-notebook/ui/organisms/NotebookCanvas';
import {
  AlertCircle,
  ArrowLeft,
  ArrowRight,
  Brain,
  Camera,
  CheckCircle2,
  FileText,
  FileUp,
  Send,
  Sparkles,
  Trash2,
  Upload,
  X,
} from 'lucide-react';
import { Button } from '@shared/ui/atoms/Button';
import {
  useDeleteGuidedExercise,
  useDiagnoseGuidedExercise,
  useGuidedExercises,
  useImportExercisesPdf,
} from '@modules/study-notebook/ui/queries/useGuidedExercises';

interface GuidedExerciseWorkspaceProps {
  courseCode: string;
  conceptTitle: string;
}

export function GuidedExerciseWorkspace({
  courseCode,
  conceptTitle,
}: GuidedExerciseWorkspaceProps) {
  const [selectedExerciseId, setSelectedExerciseId] = useState<string | null>(
    null
  );
  const [viewMode, setViewMode] = useState<'list' | 'solve'>('list');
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

  const importPdfMutation = useImportExercisesPdf();
  const diagnoseExerciseMutation = useDiagnoseGuidedExercise();
  const deleteExerciseMutation = useDeleteGuidedExercise();

  const selectedIndex = exercises.findIndex((item) => item.id === selectedExerciseId);
  const selectedExercise =
    selectedIndex >= 0 ? exercises[selectedIndex] : null;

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

  const handleImportPdfList = async (event: ChangeEvent<HTMLInputElement>) => {
    const file = event.target.files?.[0];
    if (!file) return;

    setErrorMessage(null);
    setFeedbackMessage(null);

    try {
      const imported = await importPdfMutation.mutateAsync({
        file,
        courseCode,
        concept: conceptTitle,
      });
      setFeedbackMessage(
        `${imported.length} exercícios extraídos da lista "${file.name}" pela IA.`
      );
    } catch {
      setErrorMessage(
        'Não foi possível extrair os exercícios do PDF. Verifique o arquivo e tente novamente.'
      );
    } finally {
      event.target.value = '';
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
        <div className="flex flex-wrap items-center justify-between gap-3">
          <div>
            <h3 className="text-sm font-semibold text-notebook-ink">
              Lista Guiada &amp; Correção Diagnóstica OCR
            </h3>
            <p className="text-xs text-slate-600">
              Conceito ativo: <strong>{conceptTitle}</strong> ({courseCode})
            </p>
          </div>
          <div className="flex items-center gap-2">
            <span className="rounded-md bg-notebook-paper px-2.5 py-1 text-xs font-medium text-notebook-ink">
              {exercises.length}{' '}
              {exercises.length === 1 ? 'exercício' : 'exercícios'}
            </span>
            <label className="inline-flex cursor-pointer items-center gap-1.5 rounded-lg bg-notebook-accent px-3 py-1.5 text-xs font-semibold text-white transition-opacity hover:opacity-90">
              <FileUp className="h-3.5 w-3.5" aria-hidden="true" />
              {importPdfMutation.isPending
                ? 'Extraindo lista com IA...'
                : 'Importar Lista em PDF'}
              <input
                type="file"
                accept=".pdf,.txt"
                disabled={importPdfMutation.isPending}
                onChange={handleImportPdfList}
                className="sr-only"
              />
            </label>
          </div>
        </div>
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

      {viewMode === 'list' || !selectedExercise ? (
        /* Visão 1: Lista limpa de exercícios do conceito */
        <div className="rounded-xl border border-notebook-rule bg-white/90 p-4 shadow-sm space-y-3">
          <div className="flex items-center gap-2 border-b border-notebook-rule pb-2">
            <FileText
              className="h-4 w-4 text-notebook-accent"
              aria-hidden="true"
            />
            <h4 className="text-xs font-semibold uppercase tracking-wide text-slate-600">
              Exercícios do Conceito — clique em um exercício para resolver passo a passo
            </h4>
          </div>

          {isLoading ? (
            <p className="py-6 text-center text-xs text-slate-500">
              Carregando exercícios guiados...
            </p>
          ) : isError ? (
            <p className="py-6 text-center text-xs text-red-600">
              Erro ao carregar a lista guiada.
            </p>
          ) : exercises.length === 0 ? (
            <p className="py-6 text-center text-xs text-slate-500">
              Nenhum exercício disponível ainda. Importe uma lista em PDF acima ou aguarde a preparação automática por IA.
            </p>
          ) : (
            <ul className="space-y-2.5">
              {exercises.map((exercise, index) => (
                <li
                  key={exercise.id}
                  className="rounded-xl border border-notebook-rule bg-notebook-paper/40 p-3.5 transition-colors hover:border-notebook-accent hover:bg-notebook-accent/5"
                >
                  <div className="flex items-start justify-between gap-3">
                    <button
                      type="button"
                      onClick={() => {
                        setSelectedExerciseId(exercise.id);
                        setViewMode('solve');
                      }}
                      className="flex-1 text-left"
                    >
                      <div className="mb-1.5 flex items-center justify-between gap-2">
                        <span className="text-xs font-bold uppercase text-notebook-accent">
                          Exercício {index + 1}
                        </span>
                        {exercise.renderStatusBadge()}
                      </div>
                      <p className="text-sm font-medium text-notebook-ink">
                        {exercise.prompt}
                      </p>
                      <span className="mt-2 inline-flex items-center gap-1 text-xs font-semibold text-notebook-accent">
                        Resolver passo a passo
                        <ArrowRight className="h-3.5 w-3.5" aria-hidden="true" />
                      </span>
                    </button>

                    <button
                      type="button"
                      onClick={() => handleDeleteExercise(exercise.id)}
                      disabled={deleteExerciseMutation.isPending}
                      aria-label={`Remover exercício ${index + 1}`}
                      className="rounded p-1 text-slate-400 hover:bg-white hover:text-red-600"
                    >
                      <Trash2 className="h-4 w-4" aria-hidden="true" />
                    </button>
                  </div>
                </li>
              ))}
            </ul>
          )}
        </div>
      ) : (
        /* Visão 2: Modo Foco Passo a Passo do Exercício Selecionado */
        <div className="rounded-xl border border-notebook-rule bg-white/90 p-4 shadow-sm space-y-4">
          <div className="flex flex-wrap items-center justify-between gap-2 border-b border-notebook-rule pb-3">
            <button
              type="button"
              onClick={() => setViewMode('list')}
              className="inline-flex items-center gap-1.5 rounded-lg border border-notebook-rule bg-white px-3 py-1.5 text-xs font-semibold text-notebook-ink hover:bg-notebook-paper"
            >
              <ArrowLeft className="h-3.5 w-3.5" aria-hidden="true" />
              Voltar para a lista
            </button>

            <div className="flex items-center gap-2">
              <span className="text-xs font-semibold text-slate-600">
                Exercício {selectedIndex + 1} de {exercises.length}
              </span>
              <button
                type="button"
                disabled={selectedIndex <= 0}
                onClick={() => setSelectedExerciseId(exercises[selectedIndex - 1].id)}
                className="rounded-lg border border-notebook-rule px-2.5 py-1 text-xs font-medium text-notebook-ink disabled:opacity-40 hover:bg-notebook-paper"
              >
                Anterior
              </button>
              <button
                type="button"
                disabled={selectedIndex >= exercises.length - 1}
                onClick={() => setSelectedExerciseId(exercises[selectedIndex + 1].id)}
                className="rounded-lg border border-notebook-rule px-2.5 py-1 text-xs font-medium text-notebook-ink disabled:opacity-40 hover:bg-notebook-paper"
              >
                Próximo
              </button>
            </div>
          </div>
          {selectedExercise && (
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

              {/* Resolução manuscrita salva (para revisão do aluno) */}
              {selectedExercise.ocrImageBase64 && (
                <div className="space-y-2 rounded-xl border border-notebook-rule bg-notebook-paper/50 p-3.5">
                  <span className="block text-xs font-semibold uppercase tracking-wide text-slate-600">
                    Sua resolução salva no quadro
                  </span>
                  <img
                    src={selectedExercise.ocrImageBase64}
                    alt="Resolução manuscrita salva do exercício"
                    className="max-h-72 w-auto rounded-lg border border-notebook-rule bg-white object-contain"
                  />
                </div>
              )}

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
      )}
    </div>
  );
}
