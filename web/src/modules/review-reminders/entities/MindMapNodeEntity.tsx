import type { ReactNode } from 'react';
import { AlertTriangle, CheckCircle2, Clock } from 'lucide-react';
import { Badge } from '@shared/ui/atoms/Badge';

export type MasteryStatus = 'SOLID' | 'IN_PROGRESS' | 'GAP';

export const MASTERY_STATUS_LABELS: Record<MasteryStatus, string> = {
  SOLID: 'Consolidado',
  IN_PROGRESS: 'Em Progresso',
  GAP: 'Lacuna',
};

function normalizeMasteryStatus(value: unknown): MasteryStatus {
  const candidate =
    typeof value === 'object' && value !== null && 'code' in value
      ? (value as { code?: unknown }).code
      : value;

  if (candidate === 'SOLID' || candidate === 'IN_PROGRESS' || candidate === 'GAP') {
    return candidate;
  }
  return 'IN_PROGRESS';
}

/**
 * Rich frontend domain entity for a Mind Map concept node.
 * Encapsulates mastery display rules and behaviors (pt-BR user copy).
 */
export class MindMapNodeEntity {
  public readonly id: string;
  public readonly studentId: string;
  public readonly courseCode: string;
  public readonly conceptTitle: string;
  public readonly parentNodeId: string | null;
  public readonly masteryStatus: MasteryStatus;
  public readonly notes: string | null;
  public readonly createdAt: string;
  public readonly updatedAt: string | null;

  constructor(params: {
    id: string;
    studentId: string;
    courseCode: string;
    conceptTitle: string;
    parentNodeId: string | null;
    masteryStatus: MasteryStatus;
    notes: string | null;
    createdAt: string;
    updatedAt: string | null;
  }) {
    this.id = params.id;
    this.studentId = params.studentId;
    this.courseCode = params.courseCode;
    this.conceptTitle = params.conceptTitle;
    this.parentNodeId = params.parentNodeId;
    this.masteryStatus = params.masteryStatus;
    this.notes = params.notes;
    this.createdAt = params.createdAt;
    this.updatedAt = params.updatedAt;
  }

  static fromRaw(raw: any): MindMapNodeEntity {
    return new MindMapNodeEntity({
      id: String(raw?.id ?? ''),
      studentId: String(raw?.studentId ?? ''),
      courseCode: String(raw?.courseCode ?? ''),
      conceptTitle: String(raw?.conceptTitle ?? raw?.title ?? ''),
      parentNodeId: raw?.parentNodeId ? String(raw.parentNodeId) : null,
      masteryStatus: normalizeMasteryStatus(raw?.masteryStatus),
      notes: raw?.notes != null ? String(raw.notes) : null,
      createdAt: String(raw?.createdAt ?? new Date().toISOString()),
      updatedAt: raw?.updatedAt ? String(raw.updatedAt) : null,
    });
  }

  isGap(): boolean {
    return this.masteryStatus === 'GAP';
  }

  isSolid(): boolean {
    return this.masteryStatus === 'SOLID';
  }

  isInProgress(): boolean {
    return this.masteryStatus === 'IN_PROGRESS';
  }

  renderMasteryBadge(): ReactNode {
    switch (this.masteryStatus) {
      case 'SOLID':
        return (
          <Badge variant="green" icon={CheckCircle2}>
            Consolidado
          </Badge>
        );
      case 'IN_PROGRESS':
        return (
          <Badge variant="yellow" icon={Clock}>
            Em Progresso
          </Badge>
        );
      case 'GAP':
        return (
          <Badge variant="red" icon={AlertTriangle}>
            Lacuna
          </Badge>
        );
    }
  }
}
