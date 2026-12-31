import { useEffect, useRef, useState } from 'react';
import {
  BookOpenCheck,
  Loader2,
  Mic,
  MicOff,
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

export interface SocraticVoiceTutorPanelProps {
  courseCode: string;
  conceptTitle: string;
  onInsertLatex?: (formula: string) => void;
  onStartExercise?: (prompt: string) => void;
}

export function SocraticVoiceTutorPanel({
  courseCode,
  conceptTitle,
  onInsertLatex,
  onStartExercise,
}: SocraticVoiceTutorPanelProps) {
  const [stage, setStage] = useState<SocraticStage>('DIAGNOSTIC');
  const [messages, setMessages] = useState<SocraticTutorMessage[]>([]);
  const [input, setInput] = useState('');
  const [isLoading, setIsLoading] = useState(false);
  const [isMuted, setIsMuted] = useState(false);
  const [suggestedLatex, setSuggestedLatex] = useState<string | null>(null);
  const [suggestedExercise, setSuggestedExercise] = useState<string | null>(
    null
  );
  const [masterySignal, setMasterySignal] = useState<string>('PROGRESSING');
  const [errorMsg, setErrorMsg] = useState<string | null>(null);
  const scrollRef = useRef<HTMLDivElement | null>(null);

  const {
    isSupported,
    isRecording,
    transcript,
    start: startRecording,
    stop: stopRecording,
    clear: clearTranscript,
  } = useVoiceTranscription();

  useEffect(() => {
    if (transcript.trim()) {
      setInput(transcript.trim());
    }
  }, [transcript]);

  useEffect(() => {
    setMessages([]);
    setStage('DIAGNOSTIC');
    setSuggestedLatex(null);
    setSuggestedExercise(null);
    setErrorMsg(null);
    if (typeof window !== 'undefined' && 'speechSynthesis' in window) {
      window.speechSynthesis.cancel();
    }
  }, [courseCode, conceptTitle]);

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

  const handleTurn = async (studentText?: string) => {
    if (!courseCode || !conceptTitle || isLoading) return;
    setErrorMsg(null);
    if (isRecording) stopRecording();
    clearTranscript();

    const nextHistory: SocraticTutorMessage[] = studentText
      ? [...messages, { role: 'student', text: studentText }]
      : [...messages];

    if (studentText) {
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
      });

      const updated: SocraticTutorMessage[] = [
        ...nextHistory,
        { role: 'tutor', text: response.tutorReply },
      ];
      setMessages(updated);
      setStage(response.nextStage);
      setMasterySignal(response.masterySignal);
      if (response.suggestedLatexFormula) {
        setSuggestedLatex(response.suggestedLatexFormula);
      }
      if (response.suggestedExercisePrompt) {
        setSuggestedExercise(response.suggestedExercisePrompt);
      }
      speak(response.tutorReply);
    } catch {
      setErrorMsg('Não foi possível falar com o Tutor IA agora. Tente novamente.');
    } finally {
      setIsLoading(false);
    }
  };

  return (
    <div className="rounded-xl border border-notebook-accent/30 bg-white/95 p-3.5 shadow-sm space-y-3">
      <div className="flex flex-wrap items-center justify-between gap-2 border-b border-notebook-rule pb-2">
        <div className="flex items-center gap-2">
          <Sparkles className="h-4 w-4 text-notebook-accent" aria-hidden="true" />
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
                if (!prev && typeof window !== 'undefined' && 'speechSynthesis' in window) {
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
              <Volume2 className="h-3.5 w-3.5 text-notebook-accent" aria-hidden="true" />
            )}
          </button>
        </div>
      </div>

      {messages.length === 0 ? (
        <div className="flex flex-col items-start gap-2 rounded-lg bg-notebook-paper/70 p-3 text-xs text-notebook-graphite">
          <p>
            Já viu <strong>{conceptTitle}</strong> antes? Inicie uma conversa
            rápida por áudio: a IA testa o que você lembra, explica só o que
            faltou e puxa um exercício direto para o seu quadro.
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
              onClick={() => (isRecording ? stopRecording() : startRecording())}
              title={isRecording ? 'Parar gravação' : 'Responder por voz'}
            >
              {isRecording ? 'Ouvindo...' : 'Falar'}
            </Button>
          )}
          <input
            type="text"
            value={input}
            onChange={(e) => setInput(e.target.value)}
            placeholder="Fale no microfone ou digite sua resposta..."
            className="flex-1 rounded-lg border border-notebook-rule bg-white px-2.5 py-1.5 text-xs text-notebook-ink focus:border-notebook-accent focus:outline-none"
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
