import { useCallback, useEffect, useRef, useState } from 'react';

interface SpeechRecognitionResultado {
  readonly isFinal: boolean;
  readonly [index: number]: { readonly transcript: string };
}

interface SpeechRecognitionEvento {
  readonly resultIndex: number;
  readonly results: ArrayLike<SpeechRecognitionResultado>;
}

interface SpeechRecognitionInstancia {
  lang: string;
  continuous: boolean;
  interimResults: boolean;
  onresult: ((evento: SpeechRecognitionEvento) => void) | null;
  onerror: ((evento: { error: string }) => void) | null;
  onend: (() => void) | null;
  start: () => void;
  stop: () => void;
}

type SpeechRecognitionConstrutor = new () => SpeechRecognitionInstancia;

function obterConstrutorSpeech(): SpeechRecognitionConstrutor | null {
  if (typeof window === 'undefined') return null;
  const janela = window as unknown as {
    SpeechRecognition?: SpeechRecognitionConstrutor;
    webkitSpeechRecognition?: SpeechRecognitionConstrutor;
  };
  return janela.SpeechRecognition ?? janela.webkitSpeechRecognition ?? null;
}

export interface ResultadoTranscricaoVoz {
  suportado: boolean;
  gravando: boolean;
  transcricao: string;
  erro: string | null;
  iniciar: () => void;
  parar: () => void;
  limpar: () => void;
}

/**
 * Hook de transcrição de voz via Web Speech API configurado em pt-BR
 * para a Validação Ativa (Método Feynman).
 */
export function useTranscricaoVoz(): ResultadoTranscricaoVoz {
  const reconhecimentoRef = useRef<SpeechRecognitionInstancia | null>(null);
  const [gravando, setGravando] = useState(false);
  const [transcricao, setTranscricao] = useState('');
  const [erro, setErro] = useState<string | null>(null);

  const suportado = obterConstrutorSpeech() !== null;

  const iniciar = useCallback(() => {
    const Construtor = obterConstrutorSpeech();
    if (!Construtor) {
      setErro('Web Speech API não suportada neste navegador.');
      return;
    }

    setErro(null);
    const reconhecimento = new Construtor();
    reconhecimento.lang = 'pt-BR';
    reconhecimento.continuous = true;
    reconhecimento.interimResults = true;

    reconhecimento.onresult = (evento) => {
      let textoFinal = '';
      for (let i = evento.resultIndex; i < evento.results.length; i += 1) {
        textoFinal += evento.results[i][0].transcript;
      }
      setTranscricao((anterior) =>
        anterior ? `${anterior} ${textoFinal}`.trim() : textoFinal.trim()
      );
    };

    reconhecimento.onerror = (evento) => {
      setErro(`Erro na captura de voz: ${evento.error}`);
      setGravando(false);
    };

    reconhecimento.onend = () => {
      setGravando(false);
    };

    reconhecimentoRef.current = reconhecimento;
    reconhecimento.start();
    setGravando(true);
  }, []);

  const parar = useCallback(() => {
    reconhecimentoRef.current?.stop();
    setGravando(false);
  }, []);

  const limpar = useCallback(() => {
    setTranscricao('');
    setErro(null);
  }, []);

  useEffect(() => {
    return () => {
      reconhecimentoRef.current?.stop();
    };
  }, []);

  return { suportado, gravando, transcricao, erro, iniciar, parar, limpar };
}
