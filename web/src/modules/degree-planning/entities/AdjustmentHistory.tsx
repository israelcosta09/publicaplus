import type { ReactNode } from 'react';
import { ArrowRightLeft, RotateCcw, ClipboardCheck, History } from 'lucide-react';

export class AdjustmentHistory {
  constructor(
    public readonly id: string,
    public readonly actionType: string,
    public readonly reasonStatus: string | null,
    public readonly courseCode: string,
    public readonly courseName: string,
    public readonly originQuarter: string | null,
    public readonly targetQuarter: string | null,
    public readonly chainDetails: string | null,
    public readonly createdAt: string
  ) {}

  static fromRaw(raw: any): AdjustmentHistory {
    return new AdjustmentHistory(
      String(raw?.id ?? ''),
      String(raw?.actionType ?? ''),
      raw?.reasonStatus != null ? String(raw.reasonStatus) : null,
      String(raw?.courseCode ?? ''),
      String(raw?.courseName ?? ''),
      raw?.originQuarter != null ? String(raw.originQuarter) : null,
      raw?.targetQuarter != null ? String(raw.targetQuarter) : null,
      raw?.chainDetails != null ? String(raw.chainDetails) : null,
      String(raw?.createdAt ?? '')
    );
  }

  renderActionBadge(): ReactNode {
    const normalized = this.actionType.toUpperCase();

    if (
      normalized.includes('UNDO') ||
      normalized.includes('REVERT') ||
      normalized.includes('REVERS')
    ) {
      return (
        <span className="inline-flex items-center gap-1 rounded-full border border-amber-300 bg-amber-50 px-2.5 py-0.5 text-xs font-semibold text-amber-800">
          <RotateCcw className="h-3.5 w-3.5" aria-hidden="true" />
          Reversão
        </span>
      );
    }

    if (normalized.includes('REALLOC') || normalized.includes('SHIFT') || normalized.includes('CASCADE')) {
      return (
        <span className="inline-flex items-center gap-1 rounded-full border border-sky-300 bg-sky-50 px-2.5 py-0.5 text-xs font-semibold text-sky-800">
          <ArrowRightLeft className="h-3.5 w-3.5" aria-hidden="true" />
          Realocação
        </span>
      );
    }

    if (normalized.includes('STATUS') || normalized.includes('GRADE')) {
      return (
        <span className="inline-flex items-center gap-1 rounded-full border border-emerald-300 bg-emerald-50 px-2.5 py-0.5 text-xs font-semibold text-emerald-800">
          <ClipboardCheck className="h-3.5 w-3.5" aria-hidden="true" />
          Lançamento
        </span>
      );
    }

    return (
      <span className="inline-flex items-center gap-1 rounded-full border border-stone-300 bg-stone-100 px-2.5 py-0.5 text-xs font-semibold text-stone-700">
        <History className="h-3.5 w-3.5" aria-hidden="true" />
        {this.actionType || 'Ajuste'}
      </span>
    );
  }

  getReasonLabel(): string {
    switch ((this.reasonStatus ?? '').toUpperCase()) {
      case 'FAILED':
        return 'Reprovada';
      case 'CANCELLED':
        return 'Trancada';
      case 'COMPLETED':
        return 'Concluída';
      case 'PLANNED':
        return 'Planejada';
      default:
        return this.reasonStatus ?? '—';
    }
  }

  formatCreatedAt(): string {
    if (!this.createdAt) return '—';
    const parsed = new Date(this.createdAt);
    if (Number.isNaN(parsed.getTime())) return this.createdAt;
    return parsed.toLocaleString('pt-BR', {
      day: '2-digit',
      month: '2-digit',
      year: 'numeric',
      hour: '2-digit',
      minute: '2-digit',
    });
  }
}
