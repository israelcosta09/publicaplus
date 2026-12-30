import type { ReactNode } from 'react';
import { AlertCircle, CheckCircle2, Clock } from 'lucide-react';

export type GuidedExerciseStatus = 'PENDING' | 'PARTIAL' | 'MASTERED';

export interface GuidedExerciseDiagnostic {
  summary: string;
  ocrTranscript?: string | null;
  strengths: string[];
  gaps: string[];
  nextStep?: string | null;
}

function normalizeStatus(value: unknown): GuidedExerciseStatus {
  const normalized = String(value ?? 'PENDING')
    .trim()
    .toUpperCase();

  if (normalized === 'MASTERED' || normalized === 'DOMINADO') {
    return 'MASTERED';
  }
  if (normalized === 'PARTIAL' || normalized === 'PARCIAL') {
    return 'PARTIAL';
  }
  return 'PENDING';
}

function parseStringList(value: unknown): string[] {
  if (Array.isArray(value)) {
    return value
      .map((item) => String(item ?? '').trim())
      .filter((item) => item.length > 0);
  }
  if (typeof value === 'string' && value.trim().length > 0) {
    return [value.trim()];
  }
  return [];
}

// eslint-disable-next-line @typescript-eslint/no-explicit-any
function parseDiagnosticFeedback(raw: any): GuidedExerciseDiagnostic | null {
  if (!raw) {
    return null;
  }

  let source = raw;
  if (typeof raw === 'string') {
    const trimmed = raw.trim();
    if (!trimmed) {
      return null;
    }
    try {
      source = JSON.parse(trimmed);
    } catch {
      return {
        summary: trimmed,
        ocrTranscript: null,
        strengths: [],
        gaps: [],
        nextStep: null,
      };
    }
  }

  if (typeof source !== 'object' || source === null) {
    return null;
  }

  const summary = String(
    source.summary ?? source.feedback ?? source.diagnosis ?? ''
  ).trim();
  const ocrTranscript =
    typeof source.ocrTranscript === 'string' &&
    source.ocrTranscript.trim().length > 0
      ? source.ocrTranscript.trim()
      : typeof source.transcribedText === 'string' &&
          source.transcribedText.trim().length > 0
        ? source.transcribedText.trim()
        : null;
  const strengths = parseStringList(source.strengths ?? source.correctSteps);
  const gaps = parseStringList(
    source.gaps ?? source.conceptualGaps ?? source.errors
  );
  const nextStep =
    typeof source.nextStep === 'string' && source.nextStep.trim().length > 0
      ? source.nextStep.trim()
      : typeof source.recommendation === 'string' &&
          source.recommendation.trim().length > 0
        ? source.recommendation.trim()
        : null;

  if (
    !summary &&
    !ocrTranscript &&
    strengths.length === 0 &&
    gaps.length === 0 &&
    !nextStep
  ) {
    return null;
  }

  return {
    summary:
      summary || 'Diagnóstico processado com sucesso para sua resolução.',
    ocrTranscript,
    strengths,
    gaps,
    nextStep,
  };
}

export class GuidedExerciseEntity {
  public readonly id: string;
  public readonly courseCode: string;
  public readonly conceptTitle: string;
  public readonly prompt: string;
  public readonly expectedKeySteps: string | null;
  public readonly studentAnswerText: string;
  public readonly ocrImageBase64: string | null;
  public readonly masteryStatus: GuidedExerciseStatus;
  public readonly diagnosticFeedback: GuidedExerciseDiagnostic | null;
  public readonly createdAt: string | null;
  public readonly updatedAt: string | null;

  // eslint-disable-next-line @typescript-eslint/no-explicit-any
  constructor(raw: any) {
    this.id = String(raw?.id ?? '');
    this.courseCode = String(raw?.courseCode ?? 'FVV');
    this.conceptTitle = String(raw?.conceptTitle ?? raw?.concept ?? '');
    this.prompt = String(raw?.prompt ?? raw?.statement ?? raw?.title ?? '');
    this.expectedKeySteps =
      typeof raw?.expectedKeySteps === 'string' &&
      raw.expectedKeySteps.trim().length > 0
        ? raw.expectedKeySteps.trim()
        : null;
    this.studentAnswerText = String(
      raw?.studentAnswerText ??
        raw?.studentResolution ??
        raw?.resolutionText ??
        ''
    );
    this.ocrImageBase64 =
      typeof raw?.ocrImageBase64 === 'string' &&
      raw.ocrImageBase64.trim().length > 0
        ? raw.ocrImageBase64
        : typeof raw?.handwrittenImageBase64 === 'string' &&
            raw.handwrittenImageBase64.trim().length > 0
          ? raw.handwrittenImageBase64
          : typeof raw?.imageBase64 === 'string' &&
              raw.imageBase64.trim().length > 0
            ? raw.imageBase64
            : null;
    this.masteryStatus = normalizeStatus(raw?.masteryStatus ?? raw?.status);
    this.diagnosticFeedback = parseDiagnosticFeedback(
      raw?.diagnosticFeedback ?? raw?.diagnosticFeedbackJson ?? raw?.diagnostic
    );
    this.createdAt = typeof raw?.createdAt === 'string' ? raw.createdAt : null;
    this.updatedAt = typeof raw?.updatedAt === 'string' ? raw.updatedAt : null;
  }

  // eslint-disable-next-line @typescript-eslint/no-explicit-any
  public static fromRaw(raw: any): GuidedExerciseEntity {
    return new GuidedExerciseEntity(raw);
  }

  public statusLabel(): string {
    switch (this.masteryStatus) {
      case 'MASTERED':
        return 'Dominado';
      case 'PARTIAL':
        return 'Parcial';
      default:
        return 'Pendente';
    }
  }

  public renderStatusBadge(): ReactNode {
    if (this.masteryStatus === 'MASTERED') {
      return (
        <span className="inline-flex items-center gap-1 rounded-full bg-emerald-100 px-2.5 py-0.5 text-xs font-semibold text-emerald-800">
          <CheckCircle2 className="h-3.5 w-3.5" aria-hidden="true" />
          Dominado
        </span>
      );
    }

    if (this.masteryStatus === 'PARTIAL') {
      return (
        <span className="inline-flex items-center gap-1 rounded-full bg-amber-100 px-2.5 py-0.5 text-xs font-semibold text-amber-800">
          <AlertCircle className="h-3.5 w-3.5" aria-hidden="true" />
          Parcial
        </span>
      );
    }

    return (
      <span className="inline-flex items-center gap-1 rounded-full bg-slate-100 px-2.5 py-0.5 text-xs font-semibold text-slate-700">
        <Clock className="h-3.5 w-3.5" aria-hidden="true" />
        Pendente
      </span>
    );
  }
}
