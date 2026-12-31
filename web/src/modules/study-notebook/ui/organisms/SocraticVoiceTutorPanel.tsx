import { useEffect, useRef, useState } from 'react';
import {
  BookOpenCheck,
  Loader2,
  Mic,
  MicOff,
  PenTool,
  Send,
  Sigma,
  Sparkles,
  Volume2,
  VolumeX,
} from 'lucide-react';
import { Button } from '@shared/ui/atoms/Button';
import { useVoiceTranscription } from '@modules/active-validation/ui/hooks/useVoiceTranscription';
import {
  socraticTutorGateway,
  type SocraticStage,
  type SocraticTutorMessage,
} from '@modules/study-notebook/gateways/socraticTutorGateway';

const STAGE_LABELS: Record<SocraticStage, string> = {
  DIAGNOSTIC: '1. Sonda Diagnóstica',
  EXPLAIN: '2. Micro-explicação',
  EXERCISE: '3. Prática no Quadro',
  FEYNMAN: '4. Fechamento Feynman',
};

interface PersistedSocraticSession {
  stage: SocraticStage;
  messages: SocraticTutorMessage[];
  masterySignal: string;
  detectedGaps: string[];
  suggestedLatex: string | null;
  suggestedExercise: string | null;
}

function getStorageKey(courseCode: string, conceptTitle: string): string {
  return `publicaplus:socratic:${courseCode.toUpperCase()}:${conceptTitle}`;
}

export interface SocraticVoiceTutorPanelProps {
  courseCode: string;
  conceptTitle: string;
  onInsertLatex?: (formula: string) => void;
  onStartExercise?: (prompt: string) => void;
  onExportCanvasImage?: () => Promise<string | null>;
}

export function SocraticVoiceTutorPanel({
  courseCode,
  conceptTitle,
  onInsertLatex,
  onStartExercise,
  onExportCanvasImage,
}: SocraticVoiceTutorPanelProps) {
  const [stage, setStage] = useState<SocraticStage>('DIAGNOSTIC');
  const [messages, setMessages] = useState<SocraticTutorMessage[]>([]);
  const [input, setInput] = useState('');
  const [isLoading, setIsLoading] = useState(false);
  const [isMuted, setIsMuted] = useState(false);
  const [detectedGaps, setDetectedGaps] = useState<string[]>([]);
  const [suggestedLatex, setSuggestedLatex] = useState<string | null>(null);
  const [suggestedExercise, setSuggestedExercise] = useState<string | null>(
    null
  );
  const [masterySignal, setMasterySignal] = useState<string>('PROGRESSING');
  const [errorMsg, setErrorMsg] = useState<string | null>(null);
  const scrollRef = useRef<HTMLDivElement | null>(null);
  const pauseTimerRef = useRef<number | null>(null);
  const ignoredTranscriptRef = useRef<string>('');

  const {
    isSupported,
    isRecording,
    transcript,
    start: startRecording,
    stop: stopRecording,
    clear: clearTranscript,
  } = useVoiceTranscription();

  // Restore saved conversation for this course/concept
  useEffect(() => {
    if (typeof window !== 'undefined' && 'speechSynthesis' in window) {
      window.speechSynthesis.cancel();
    }
    if (pauseTimerRef.current) {
      window.clearTimeout(pauseTimerRef.current);
      pauseTimerRef.current = null;
    }
    stopRecording();
    clearTranscript();
    ignoredTranscriptRef.current = '';
    setInput('');
    setErrorMsg(null);

    try {
      const raw = window.localStorage.getItem(
        getStorageKey(courseCode, conceptTitle)
      );
      if (raw) {
        const saved = JSON.parse(raw) as PersistedSocraticSession;
        setStage(saved.stage ?? 'DIAGNOSTIC');
        setMessages(Array.isArray(saved.messages) ? saved.messages : []);
        setMasterySignal(saved.masterySignal ?? 'PROGRESSING');
        setDetectedGaps(Array.isArray(saved.detectedGaps) ? saved.detectedGaps : []);
        setSuggestedLatex(saved.suggestedLatex ?? null);
        setSuggestedExercise(saved.suggestedExercise ?? null);
        return;
      }
    } catch {
      // ignore corrupted storage
    }

    setMessages([]);
    setStage('DIAGNOSTIC');
    setMasterySignal('PROGRESSING');
    setDetectedGaps([]);
    setSuggestedLatex(null);
    setSuggestedExercise(null);
  }, [courseCode, conceptTitle]);

  // Persist conversation whenever it updates
  useEffect(() => {
    if (!courseCode || !conceptTitle || messages.length === 0) return;
    try {
      const payload: PersistedSocraticSession = {
        stage,
        messages,
        masterySignal,
        detectedGaps,
        suggestedLatex,
        suggestedExercise,
      };
      window.localStorage.setItem(
        getStorageKey(courseCode, conceptTitle),
        JSON.stringify(payload)
      );
    } catch {
      // ignore storage quota errors
    }
  }, [
    courseCode,
    conceptTitle,
    stage,
    messages,
    masterySignal,
    detectedGaps,
    suggestedLatex,
    suggestedExercise,
  ]);

  // Sync voice transcript without concatenating previously sent messages
  useEffect(() => {
    const clean = transcript.trim();
    if (!clean || clean === ignoredTranscriptRef.current) {
      return;
    }
    setInput(clean);
  }, [transcript]);

  // Auto-send after 2.5 seconds of silence while recording
  useEffect(() => {
    if (pauseTimerRef.current) {
      window.clearTimeout(pauseTimerRef.current);
      pauseTimerRef.current = null;
    }
    if (!isRecording || !input.trim() || isLoading) {
      return;
    }
    pauseTimerRef.current = window.setTimeout(() => {
      const textToSend = input.trim();
      if (textToSend) {
        void handleTurn(textToSend);
      }
    }, 2500);

    return () => {
      if (pauseTimerRef.current) {
        window.clearTimeout(pauseTimerRef.current);
        pauseTimerRef.current = null;
      }
    };
  }, [input, isRecording, isLoading]);

  useEffect(() => {
    if (scrollRef.current) {
      scrollRef.current.scrollTop = scrollRef.current.scrollHeight;
    }
  }, [messages]);

  const speak = (text: string) => {
    if (
      isMuted ||
      typeof window === 'undefined' ||
      !('speechSynthesis' in window)
    ) {
      return;
    }
    window.speechSynthesis.cancel();
    const utterance = new SpeechSynthesisUtterance(text);
    utterance.lang = 'pt-BR';
    utterance.rate = 1.05;
    window.speechSynthesis.speak(utterance);
  };

  const handleTurn = async (studentText?: string, includeCanvas = false) => {
    if (!courseCode || !conceptTitle || isLoading) return;
    setErrorMsg(null);
    if (pauseTimerRef.current) {
      window.clearTimeout(pauseTimerRef.current);
      pauseTimerRef.current = null;
    }
    if (isRecording) stopRecording();
    ignoredTranscriptRef.current = transcript.trim();
    clearTranscript();

    let canvasImageBase64: string | undefined;
    if (includeCanvas && onExportCanvasImage) {
      const exported = await onExportCanvasImage();
      if (exported) {
        canvasImageBase64 = exported;
      }
    }

    const displayStudentMsg =
      studentText ||
      (canvasImageBase64 ? '[Enviei minha resposta desenhada no quadro]' : undefined);

    const nextHistory: SocraticTutorMessage[] = displayStudentMsg
      ? [...messages, { role: 'student', text: displayStudentMsg }]
      : [...messages];

    if (displayStudentMsg) {
      setMessages(nextHistory);
      setInput('');
    }

    setIsLoading(true);
    try {
      const response = await socraticTutorGateway.runTurn({
        courseCode,
        conceptTitle,
        stage,
        history: nextHistory,
        studentMessage: studentText,
        canvasImageBase64,
      });

      const updated: SocraticTutorMessage[] = [
        ...nextHistory,
        { role: 'tutor', text: response.tutorReply },
      ];
      setMessages(updated);
      setStage(response.nextStage);
      setMasterySignal(response.masterySignal);
      if (response.detectedGaps?.length) {
        setDetectedGaps((prev) =>
          Array.from(new Set([...prev, ...response.detectedGaps]))
        );
      }
      if (response.suggestedLatexFormula) {
        setSuggestedLatex(response.suggestedLatexFormula);
      }
      if (response.suggestedExercisePrompt) {
        setSuggestedExercise(response.suggestedExercisePrompt);
      }
      speak(response.tutorReply);
    } catch {
      setErrorMsg(
        'Não foi possível falar com o Tutor IA agora. Tente novamente.'
      );
    } finally {
      setIsLoading(false);
    }
  };

  return (
    <div className="rounded-xl border border-notebook-accent/30 bg-white/95 p-3.5 shadow-sm space-y-3">
      <div className="flex flex-wrap items-center justify-between gap-2 border-b border-notebook-rule pb-2">
        <div className="flex items-center gap-2">
          <Sparkles
            className="h-4 w-4 text-notebook-accent"
            aria-hidden="true"
          />
          <span className="text-sm font-bold text-notebook-ink">
            Tutor Socrático por Voz
          </span>
          <span className="rounded-full bg-sky-50 px-2 py-0.5 text-[11px] font-semibold text-sky-800">
            {STAGE_LABELS[stage]}
          </span>
        </div>

        <div className="flex items-center gap-1.5">
          {masterySignal === 'MASTERED' && (
            <span className="rounded-full bg-emerald-50 px-2 py-0.5 text-[11px] font-semibold text-emerald-700">
              Dominado
            </span>
          )}
          <button
            type="button"
            onClick={() => {
              setIsMuted((prev) => {
                if (
                  !prev &&
                  typeof window !== 'undefined' &&
                  'speechSynthesis' in window
                ) {
                  window.speechSynthesis.cancel();
                }
                return !prev;
              });
            }}
            className="rounded-lg border border-notebook-rule p-1.5 text-slate-600 hover:bg-notebook-paper"
            title={isMuted ? 'Ativar voz da IA' : 'Silenciar voz da IA'}
          >
            {isMuted ? (
              <VolumeX className="h-3.5 w-3.5" aria-hidden="true" />
            ) : (
              <Volume2
                className="h-3.5 w-3.5 text-notebook-accent"
                aria-hidden="true"
              />
            )}
          </button>
        </div>
      </div>

      {messages.length === 0 ? (
        <div className="flex flex-col items-start gap-2 rounded-lg bg-notebook-paper/70 p-3 text-xs text-notebook-graphite">
          <p>
            Já viu <strong>{conceptTitle}</strong> antes? Inicie uma conversa
            por áudio: a IA testa o que você lembra, lê o que você desenhar no
            quadro com a S Pen e envia automaticamente após uma pausa de 2,5s.
          </p>
          <Button
            variant="primary"
            size="sm"
            icon={isLoading ? Loader2 : Sparkles}
            disabled={isLoading}
            onClick={() => void handleTurn()}
          >
            {isLoading ? 'Iniciando sonda...' : 'Iniciar Sonda por Voz'}
          </Button>
        </div>
      ) : (
        <div
          ref={scrollRef}
          className="max-h-48 space-y-2 overflow-y-auto pr-1 text-xs"
        >
          {messages.map((msg, idx) => (
            <div
              key={idx}
              className={`rounded-lg px-3 py-2 leading-relaxed ${
                msg.role === 'tutor'
                  ? 'bg-sky-50/90 text-notebook-ink border border-sky-100'
                  : 'ml-6 bg-notebook-accent/10 text-notebook-ink'
              }`}
            >
              <span className="mb-0.5 block text-[10px] font-bold uppercase tracking-wide text-slate-500">
                {msg.role === 'tutor' ? 'Tutor IA' : 'Você'}
              </span>
              {msg.text}
            </div>
          ))}
        </div>
      )}

      {(suggestedLatex || suggestedExercise) && (
        <div className="flex flex-wrap gap-2">
          {suggestedLatex && onInsertLatex && (
            <Button
              variant="secondary"
              size="sm"
              icon={Sigma}
              onClick={() => onInsertLatex(suggestedLatex)}
            >
              Jogar fórmula no quadro
            </Button>
          )}
          {suggestedExercise && onStartExercise && (
            <Button
              variant="primary"
              size="sm"
              icon={BookOpenCheck}
              onClick={() => onStartExercise(suggestedExercise)}
            >
              Resolver exercício sugerido
            </Button>
          )}
        </div>
      )}

      {errorMsg && <p className="text-xs text-red-600">{errorMsg}</p>}

      {messages.length > 0 && (
        <form
          className="flex flex-wrap items-center gap-1.5"
          onSubmit={(e) => {
            e.preventDefault();
            const trimmed = input.trim();
            if (trimmed) void handleTurn(trimmed);
          }}
        >
          {isSupported && (
            <Button
              type="button"
              variant={isRecording ? 'primary' : 'secondary'}
              size="sm"
              icon={isRecording ? MicOff : Mic}
              onClick={() => {
                if (isRecording) {
                  stopRecording();
                } else {
                  ignoredTranscriptRef.current = '';
                  clearTranscript();
                  setInput('');
                  startRecording();
                }
              }}
              title={
                isRecording
                  ? 'Parar gravação (envia sozinho após 2,5s de pausa)'
                  : 'Responder por voz (envio automático após pausa)'
              }
            >
              {isRecording ? 'Ouvindo...' : 'Falar'}
            </Button>
          )}

          {onExportCanvasImage && (
            <Button
              type="button"
              variant="secondary"
              size="sm"
              icon={PenTool}
              disabled={isLoading}
              onClick={() => void handleTurn(input.trim() || undefined, true)}
              title="Envia o que você desenhou/escreveu no quadro para o Tutor IA validar"
            >
              Validar Quadro
            </Button>
          )}

          <input
            type="text"
            value={input}
            onChange={(e) => setInput(e.target.value)}
            placeholder="Fale (envia após pausa) ou digite..."
            className="min-w-[160px] flex-1 rounded-lg border border-notebook-rule bg-white px-2.5 py-1.5 text-xs text-notebook-ink focus:border-notebook-accent focus:outline-none"
          />
          <Button
            type="submit"
            variant="primary"
            size="sm"
            icon={isLoading ? Loader2 : Send}
            disabled={isLoading || !input.trim()}
          >
            Enviar
          </Button>
        </form>
      )}
    </div>
  );
}
