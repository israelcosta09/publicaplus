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
import { useGuidedExercises } from '@modules/study-notebook/ui/queries/useGuidedExercises';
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

export interface PersistedSocraticSession {
  stage: SocraticStage;
  messages: SocraticTutorMessage[];
  masterySignal: string;
  detectedGaps: string[];
  suggestedLatex: string | null;
  suggestedExercise: string | null;
}

export interface SocraticVoiceTutorPanelProps {
  courseCode: string;
  conceptTitle: string;
  heightClass?: string;
  savedSession?: PersistedSocraticSession | null;
  onSessionChange?: (session: PersistedSocraticSession) => void;
  onInsertLatex?: (formula: string) => void;
  onStartExercise?: (prompt: string) => void;
  onExportCanvasImage?: () => Promise<string | null>;
}

export function SocraticVoiceTutorPanel({
  courseCode,
  conceptTitle,
  heightClass = 'h-[620px]',
  savedSession,
  onSessionChange,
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
  const { data: guidedExercises = [] } = useGuidedExercises(
    courseCode,
    conceptTitle
  );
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

  // Restore saved conversation from PostgreSQL (synced across tablet & desktop)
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

    if (savedSession && Array.isArray(savedSession.messages)) {
      setStage(savedSession.stage ?? 'DIAGNOSTIC');
      setMessages(savedSession.messages);
      setMasterySignal(savedSession.masterySignal ?? 'PROGRESSING');
      setDetectedGaps(
        Array.isArray(savedSession.detectedGaps) ? savedSession.detectedGaps : []
      );
      setSuggestedLatex(savedSession.suggestedLatex ?? null);
      setSuggestedExercise(savedSession.suggestedExercise ?? null);
      return;
    }

    setMessages([]);
    setStage('DIAGNOSTIC');
    setMasterySignal('PROGRESSING');
    setDetectedGaps([]);
    setSuggestedLatex(null);
    setSuggestedExercise(null);
  }, [courseCode, conceptTitle, savedSession]);

  // Persist conversation to PostgreSQL via NotebookPage auto-save
  const persistSession = (next: PersistedSocraticSession) => {
    onSessionChange?.(next);
  };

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
    const synth = window.speechSynthesis;
    synth.cancel();
    if (synth.paused) {
      synth.resume();
    }

    const pickNaturalPtVoice = () => {
      const voices = synth.getVoices();
      const ptVoices = voices.filter((v) =>
        v.lang.toLowerCase().startsWith('pt')
      );
      return (
        ptVoices.find((v) => /natural|neural|online/i.test(v.name)) ??
        ptVoices.find((v) => /google/i.test(v.name)) ??
        ptVoices.find((v) => /francisca|thalita|antonio|luciana/i.test(v.name)) ??
        ptVoices.find((v) => v.lang.toLowerCase() === 'pt-br') ??
        ptVoices[0]
      );
    };

    // Split into short sentences to avoid Chrome's ~15s SpeechSynthesis cutoff bug
    const sentences = (text.match(/[^.!?]+[.!?]*/g) ?? [text])
      .map((s) => s.trim())
      .filter(Boolean);

    window.setTimeout(() => {
      const preferredVoice = pickNaturalPtVoice();
      for (const sentence of sentences) {
        const utterance = new SpeechSynthesisUtterance(sentence);
        utterance.lang = 'pt-BR';
        utterance.rate = 1.0;
        utterance.pitch = 1.0;
        if (preferredVoice) {
          utterance.voice = preferredVoice;
        }
        synth.speak(utterance);
      }
    }, 60);
  };

  const handleTurn = async (studentText?: string, includeCanvas = true) => {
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
      (canvasImageBase64 && messages.length > 0
        ? '[Enviei minha resposta desenhada no quadro]'
        : undefined);

    const nextHistory: SocraticTutorMessage[] = displayStudentMsg
      ? [...messages, { role: 'student', text: displayStudentMsg }]
      : [...messages];

    if (displayStudentMsg) {
      setMessages(nextHistory);
      setInput('');
    }

    setIsLoading(true);
    try {
      const exercisePrompts = guidedExercises
        .map((e) => e.prompt?.trim())
        .filter((p): p is string => Boolean(p))
        .slice(0, 8);

      const response = await socraticTutorGateway.runTurn({
        courseCode,
        conceptTitle,
        stage,
        history: nextHistory,
        studentMessage: studentText,
        canvasImageBase64,
        exercisePrompts: exercisePrompts.length > 0 ? exercisePrompts : undefined,
      });

      const updated: SocraticTutorMessage[] = [
        ...nextHistory,
        { role: 'tutor', text: response.tutorReply },
      ];
      const nextGaps = response.detectedGaps?.length
        ? Array.from(new Set([...detectedGaps, ...response.detectedGaps]))
        : detectedGaps;
      const nextLatex = response.suggestedLatexFormula ?? suggestedLatex;
      const nextExercise = response.suggestedExercisePrompt ?? suggestedExercise;

      setMessages(updated);
      setStage(response.nextStage);
      setMasterySignal(response.masterySignal);
      setDetectedGaps(nextGaps);
      setSuggestedLatex(nextLatex);
      setSuggestedExercise(nextExercise);

      if (
        response.suggestedLatexFormula &&
        response.suggestedLatexFormula !== suggestedLatex
      ) {
        onInsertLatex?.(response.suggestedLatexFormula);
      }

      persistSession({
        stage: response.nextStage,
        messages: updated,
        masterySignal: response.masterySignal,
        detectedGaps: nextGaps,
        suggestedLatex: nextLatex,
        suggestedExercise: nextExercise,
      });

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
    <div
      className={`flex flex-col rounded-xl border border-notebook-rule bg-white/95 shadow-sm overflow-hidden ${heightClass}`}
    >
      <div className="flex items-center justify-between gap-2 border-b border-notebook-rule bg-notebook-paper/70 px-4 py-2.5 shrink-0">
        <div className="flex items-center gap-2 min-w-0">
          <Sparkles
            className="h-4 w-4 shrink-0 text-notebook-accent"
            aria-hidden="true"
          />
          <span className="truncate text-sm font-bold text-notebook-ink">
            Tutor Socrático
          </span>
          <span className="shrink-0 rounded-full bg-sky-100/80 px-2.5 py-0.5 text-[11px] font-semibold text-sky-800">
            {STAGE_LABELS[stage]}
          </span>
        </div>

        <div className="flex items-center gap-1.5 shrink-0">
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
            className="rounded-lg border border-notebook-rule bg-white p-1.5 text-slate-600 hover:bg-notebook-paper"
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
        <div className="flex flex-1 flex-col items-center justify-center gap-3 p-6 text-center text-xs text-notebook-graphite">
          <div className="flex h-12 w-12 items-center justify-center rounded-2xl bg-sky-50 text-notebook-accent">
            <Sparkles className="h-6 w-6" aria-hidden="true" />
          </div>
          <p className="max-w-sm leading-relaxed">
            Já viu <strong>{conceptTitle}</strong> antes? Inicie uma conversa
            por áudio: a IA testa o que você lembra
            {guidedExercises.length > 0
              ? ` com base nos ${guidedExercises.length} exercícios da sua lista`
              : ''}
            , lê o que você desenhar no quadro e envia automaticamente após uma
            pausa de 2,5s.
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
          className="flex-1 space-y-2.5 overflow-y-auto px-4 py-3 text-[13px]"
        >
          {messages.map((msg, idx) => (
            <div
              key={idx}
              className={`rounded-2xl px-3.5 py-2.5 leading-relaxed ${
                msg.role === 'tutor'
                  ? 'mr-6 rounded-tl-sm border border-sky-100 bg-sky-50/70 text-notebook-ink'
                  : 'ml-10 rounded-tr-sm bg-notebook-accent/12 text-notebook-ink'
              }`}
            >
              <div className="mb-0.5 flex items-center justify-between gap-2">
                <span className="text-[10px] font-bold uppercase tracking-wider text-slate-500">
                  {msg.role === 'tutor' ? 'Tutor IA' : 'Você'}
                </span>
                {msg.role === 'tutor' && (
                  <button
                    type="button"
                    onClick={() => speak(msg.text)}
                    className="rounded p-0.5 text-slate-400 hover:bg-white hover:text-notebook-accent"
                    title="Ouvir esta fala novamente"
                  >
                    <Volume2 className="h-3 w-3" aria-hidden="true" />
                  </button>
                )}
              </div>
              {msg.text}
            </div>
          ))}
        </div>
      )}

      {errorMsg && (
        <p className="px-4 py-1 text-xs text-red-600 shrink-0">{errorMsg}</p>
      )}

      {messages.length > 0 && (
        <div className="border-t border-notebook-rule bg-notebook-paper/40 px-3 py-2.5 space-y-2 shrink-0">
          {suggestedExercise && onStartExercise && (
            <div className="flex items-center justify-between gap-2">
              <Button
                variant="secondary"
                size="sm"
                icon={BookOpenCheck}
                onClick={() => onStartExercise(suggestedExercise)}
              >
                Resolver exercício sugerido
              </Button>
              {suggestedLatex && onInsertLatex && (
                <button
                  type="button"
                  onClick={() => onInsertLatex(suggestedLatex)}
                  className="inline-flex items-center gap-1 text-[11px] font-medium text-notebook-accent hover:underline"
                >
                  <Sigma className="h-3 w-3" aria-hidden="true" />
                  Reinserir fórmula
                </button>
              )}
            </div>
          )}

          <form
            className="flex items-center gap-1.5"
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
                    : 'Falar (envio automático após pausa)'
                }
              >
                {isRecording ? 'Ouvindo' : 'Falar'}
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
                title="Enviar quadro atual para o Tutor IA validar"
              >
                Quadro
              </Button>
            )}

            <input
              type="text"
              value={input}
              onChange={(e) => setInput(e.target.value)}
              placeholder="Fale ou digite..."
              className="min-w-0 flex-1 rounded-full border border-notebook-rule bg-white px-3 py-1.5 text-xs text-notebook-ink focus:border-notebook-accent focus:outline-none"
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
        </div>
      )}
    </div>
  );
}
