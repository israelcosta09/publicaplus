import type { ReactNode } from 'react';
import { AlertCircle, CheckCircle2, Clock, TrendingUp } from 'lucide-react';
import { Badge, type BadgeVariant } from '@shared/ui/atoms/Badge';

export type MasteryLevel = 'REVIEW' | 'DEVELOPING' | 'MASTERED';

export class FeynmanSessionEntity {
  public readonly id: string;
  public readonly courseCode: string;
  public readonly conceptTitle: string;
  public readonly studentExplanation: string;
  public readonly clarityScore: number;
  public readonly masteryLevel: MasteryLevel | null;
  public readonly feedbackSummary: string;
  public readonly guidingQuestion: string;
  public readonly updatedAt: string | null;
  public readonly createdAt: string;

  // eslint-disable-next-line @typescript-eslint/no-explicit-any
  constructor(raw: any) {
    this.id = String(raw?.id ?? '');
    this.courseCode = String(raw?.courseCode ?? 'FVV');
    this.conceptTitle = String(raw?.conceptTitle ?? '');
    this.studentExplanation = String(
      raw?.studentExplanation ?? raw?.explanation ?? raw?.transcript ?? ''
    );

    const rawScore = raw?.clarityScore;
    this.clarityScore =
      rawScore !== null && rawScore !== undefined && Number.isFinite(Number(rawScore))
        ? Math.max(0, Math.min(100, Math.round(Number(rawScore))))
        : 0;

    this.feedbackSummary = String(
      raw?.feedbackSummary ?? raw?.diagnosticFeedback ?? raw?.feedback ?? ''
    );
    this.guidingQuestion = String(
      raw?.guidingQuestion ?? raw?.socraticQuestion ?? ''
    );
    this.updatedAt =
      typeof raw?.updatedAt === 'string' && raw.updatedAt.trim().length > 0
        ? raw.updatedAt
        : null;
    this.createdAt =
      typeof raw?.createdAt === 'string' && raw.createdAt.trim().length > 0
        ? raw.createdAt
        : new Date().toISOString();

    this.masteryLevel = FeynmanSessionEntity.resolveMasteryLevel(
      raw?.masteryLevel,
      this.clarityScore,
      this.isEvaluated()
    );
  }

  // eslint-disable-next-line @typescript-eslint/no-explicit-any
  public static fromRaw(raw: any): FeynmanSessionEntity {
    return new FeynmanSessionEntity(raw);
  }

  private static resolveMasteryLevel(
    rawLevel: unknown,
    clarityScore: number,
    evaluated: boolean
  ): MasteryLevel | null {
    if (!evaluated) {
      return null;
    }

    if (typeof rawLevel === 'string' && rawLevel.trim().length > 0) {
      const normalized = rawLevel.trim().toUpperCase();
      if (normalized === 'MASTERED' || normalized === 'DOMINADO') {
        return 'MASTERED';
      }
      if (
        normalized === 'DEVELOPING' ||
        normalized === 'EVOLVING' ||
        normalized === 'IN_PROGRESS' ||
        normalized === 'EM_EVOLUCAO' ||
        normalized === 'EM EVOLUÇÃO'
      ) {
        return 'DEVELOPING';
      }
      if (
        normalized === 'REVIEW' ||
        normalized === 'NEEDS_REVIEW' ||
        normalized === 'REVISAR'
      ) {
        return 'REVIEW';
      }
    }

    if (clarityScore >= 80) {
      return 'MASTERED';
    }
    if (clarityScore >= 50) {
      return 'DEVELOPING';
    }
    return 'REVIEW';
  }

  public isEvaluated(): boolean {
    return this.feedbackSummary.trim().length > 0;
  }

  public masteryLabel(): string {
    switch (this.masteryLevel) {
      case 'MASTERED':
        return 'Dominado';
      case 'DEVELOPING':
        return 'Em Evolução';
      case 'REVIEW':
        return 'Revisar';
      default:
        return 'Aguardando Avaliação';
    }
  }

  public scoreColorClass(): string {
    if (!this.isEvaluated()) {
      return 'text-slate-500';
    }
    if (this.clarityScore >= 80) {
      return 'text-emerald-600';
    }
    if (this.clarityScore >= 50) {
      return 'text-amber-600';
    }
    return 'text-red-600';
  }

  public scoreBarColorClass(): string {
    if (!this.isEvaluated()) {
      return 'bg-slate-300';
    }
    if (this.clarityScore >= 80) {
      return 'bg-emerald-500';
    }
    if (this.clarityScore >= 50) {
      return 'bg-amber-500';
    }
    return 'bg-red-500';
  }

  public renderMasteryBadge(): ReactNode {
    if (this.masteryLevel === 'MASTERED') {
      return (
        <Badge variant="green" icon={CheckCircle2}>
          Dominado
        </Badge>
      );
    }
    if (this.masteryLevel === 'DEVELOPING') {
      return (
        <Badge variant="yellow" icon={TrendingUp}>
          Em Evolução
        </Badge>
      );
    }
    if (this.masteryLevel === 'REVIEW') {
      return (
        <Badge variant="red" icon={AlertCircle}>
          Revisar
        </Badge>
      );
    }

    const fallbackVariant: BadgeVariant = 'neutral';
    return (
      <Badge variant={fallbackVariant} icon={Clock}>
        Aguardando Avaliação
      </Badge>
    );
  }

  public formattedDate(): string {
    const date = new Date(this.createdAt);
    if (Number.isNaN(date.getTime())) {
      return '';
    }
    return new Intl.DateTimeFormat('pt-BR', {
      day: '2-digit',
      month: '2-digit',
      year: 'numeric',
      hour: '2-digit',
      minute: '2-digit',
    }).format(date);
  }
}
