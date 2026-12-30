import type { ReactNode } from 'react';
import { CalendarClock, CheckCircle2, Flame } from 'lucide-react';
import { Badge } from '@shared/ui/atoms/Badge';

export type ExamReviewSessionStatus = 'PLANNED' | 'IN_PROGRESS' | 'COMPLETED';

function normalizeSessionStatus(value: unknown): ExamReviewSessionStatus {
  if (value === 'COMPLETED' || value === 'IN_PROGRESS' || value === 'PLANNED') {
    return value;
  }
  return 'PLANNED';
}

/**
 * Rich frontend domain entity for an Exam Review Session (Modo Revisão de Prova).
 * Parses prioritized focus concepts and renders status badges in pt-BR.
 */
export class ExamReviewSessionEntity {
  public readonly id: string;
  public readonly studentId: string;
  public readonly courseCode: string;
  public readonly title: string;
  public readonly examDate: string | null;
  public readonly focusConceptsJson: string;
  public readonly status: ExamReviewSessionStatus;
  public readonly createdAt: string;
  public readonly completedAt: string | null;

  constructor(params: {
    id: string;
    studentId: string;
    courseCode: string;
    title: string;
    examDate: string | null;
    focusConceptsJson: string;
    status: ExamReviewSessionStatus;
    createdAt: string;
    completedAt: string | null;
  }) {
    this.id = params.id;
    this.studentId = params.studentId;
    this.courseCode = params.courseCode;
    this.title = params.title;
    this.examDate = params.examDate;
    this.focusConceptsJson = params.focusConceptsJson;
    this.status = params.status;
    this.createdAt = params.createdAt;
    this.completedAt = params.completedAt;
  }

  static fromRaw(raw: any): ExamReviewSessionEntity {
    let focusConceptsJson = '[]';
    if (typeof raw?.focusConceptsJson === 'string') {
      focusConceptsJson = raw.focusConceptsJson;
    } else if (Array.isArray(raw?.focusConcepts)) {
      focusConceptsJson = JSON.stringify(raw.focusConcepts);
    } else if (Array.isArray(raw?.focusConceptsJson)) {
      focusConceptsJson = JSON.stringify(raw.focusConceptsJson);
    }

    const rawExamDate = raw?.targetExamDate ?? raw?.examDate ?? null;
    const resolvedStatus: ExamReviewSessionStatus =
      raw?.completed === true
        ? 'COMPLETED'
        : normalizeSessionStatus(raw?.status);

    return new ExamReviewSessionEntity({
      id: String(raw?.id ?? ''),
      studentId: String(raw?.studentId ?? ''),
      courseCode: String(raw?.courseCode ?? ''),
      title: String(raw?.title ?? ''),
      examDate: rawExamDate ? String(rawExamDate) : null,
      focusConceptsJson,
      status: resolvedStatus,
      createdAt: String(raw?.createdAt ?? new Date().toISOString()),
      completedAt: raw?.completedAt ? String(raw.completedAt) : null,
    });
  }

  isCompleted(): boolean {
    return this.status === 'COMPLETED';
  }

  parseFocusConcepts(): string[] {
    if (!this.focusConceptsJson.trim()) {
      return [];
    }

    try {
      const parsed: unknown = JSON.parse(this.focusConceptsJson);
      if (Array.isArray(parsed)) {
        return parsed
          .map((item) => {
            if (typeof item === 'string') return item.trim();
            if (item && typeof item === 'object' && 'conceptTitle' in item) {
              return String((item as { conceptTitle: unknown }).conceptTitle).trim();
            }
            if (item && typeof item === 'object' && 'title' in item) {
              return String((item as { title: unknown }).title).trim();
            }
            return String(item ?? '').trim();
          })
          .filter(Boolean);
      }
    } catch {
      return this.focusConceptsJson
        .split(',')
        .map((item) => item.trim())
        .filter(Boolean);
    }

    return [];
  }

  renderStatusBadge(): ReactNode {
    switch (this.status) {
      case 'COMPLETED':
        return (
          <Badge variant="green" icon={CheckCircle2}>
            Concluída
          </Badge>
        );
      case 'IN_PROGRESS':
        return (
          <Badge variant="yellow" icon={Flame}>
            Em Andamento
          </Badge>
        );
      case 'PLANNED':
        return (
          <Badge variant="blue" icon={CalendarClock}>
            Planejada
          </Badge>
        );
    }
  }
}
