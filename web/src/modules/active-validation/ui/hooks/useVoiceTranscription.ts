import { useCallback, useEffect, useRef, useState } from 'react';

interface SpeechRecognitionResultItem {
  readonly isFinal: boolean;
  readonly [index: number]: { readonly transcript: string };
}

interface SpeechRecognitionEventLike {
  readonly resultIndex: number;
  readonly results: ArrayLike<SpeechRecognitionResultItem>;
}

interface SpeechRecognitionInstance {
  lang: string;
  continuous: boolean;
  interimResults: boolean;
  onresult: ((event: SpeechRecognitionEventLike) => void) | null;
  onerror: ((event: { error: string }) => void) | null;
  onend: (() => void) | null;
  start: () => void;
  stop: () => void;
}

type SpeechRecognitionConstructor = new () => SpeechRecognitionInstance;

function getSpeechRecognitionConstructor(): SpeechRecognitionConstructor | null {
  if (typeof window === 'undefined') return null;
  const win = window as unknown as {
    SpeechRecognition?: SpeechRecognitionConstructor;
    webkitSpeechRecognition?: SpeechRecognitionConstructor;
  };
  return win.SpeechRecognition ?? win.webkitSpeechRecognition ?? null;
}

export interface VoiceTranscriptionResult {
  isSupported: boolean;
  isRecording: boolean;
  transcript: string;
  error: string | null;
  start: () => void;
  stop: () => void;
  clear: () => void;
}

/**
 * Voice transcription hook via Web Speech API configured in pt-BR
 * for Active Validation (Feynman Method).
 */
export function useVoiceTranscription(): VoiceTranscriptionResult {
  const recognitionRef = useRef<SpeechRecognitionInstance | null>(null);
  const finalTranscriptRef = useRef('');
  const [isRecording, setIsRecording] = useState(false);
  const [transcript, setTranscript] = useState('');
  const [error, setError] = useState<string | null>(null);

  const isSupported = getSpeechRecognitionConstructor() !== null;

  const start = useCallback(() => {
    const Constructor = getSpeechRecognitionConstructor();
    if (!Constructor) {
      setError('Web Speech API não suportada neste navegador.');
      return;
    }

    setError(null);
    const recognition = new Constructor();
    recognition.lang = 'pt-BR';
    recognition.continuous = true;
    recognition.interimResults = true;

    recognition.onresult = (event) => {
      let newlyFinalized = '';
      let interim = '';

      for (let i = event.resultIndex; i < event.results.length; i += 1) {
        const result = event.results[i];
        const text = result[0]?.transcript ?? '';
        if (result.isFinal) {
          newlyFinalized += text;
        } else {
          interim += text;
        }
      }

      if (newlyFinalized.trim()) {
        finalTranscriptRef.current = finalTranscriptRef.current
          ? `${finalTranscriptRef.current} ${newlyFinalized.trim()}`.trim()
          : newlyFinalized.trim();
      }

      const combined = interim.trim()
        ? `${finalTranscriptRef.current} ${interim.trim()}`.trim()
        : finalTranscriptRef.current;

      setTranscript(combined);
    };

    recognition.onerror = (event) => {
      setError(`Erro na captura de voz: ${event.error}`);
      setIsRecording(false);
    };

    recognition.onend = () => {
      setIsRecording(false);
    };

    recognitionRef.current = recognition;
    recognition.start();
    setIsRecording(true);
  }, []);

  const stop = useCallback(() => {
    recognitionRef.current?.stop();
    setIsRecording(false);
  }, []);

  const clear = useCallback(() => {
    finalTranscriptRef.current = '';
    setTranscript('');
    setError(null);
  }, []);

  useEffect(() => {
    return () => {
      recognitionRef.current?.stop();
    };
  }, []);

  return { isSupported, isRecording, transcript, error, start, stop, clear };
}
