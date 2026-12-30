import type { ReactNode } from 'react';
import {
  AlertTriangle,
  CalendarClock,
  CheckCircle2,
  ClipboardList,
  PackageCheck,
  RefreshCw,
} from 'lucide-react';
import { Badge } from '@shared/ui/atoms/Badge';

export type ReminderType = 'EXAM' | 'REVIEW' | 'DELIVERY' | 'LIST';

export interface ReminderDTO {
  id: string;
  studentId: string;
  title: string;
  description: string;
  courseName?: string | null;
  type: ReminderType;
  scheduledFor: string;
  completed: boolean;
  createdAt: string;
  updatedAt?: string | null;
}

export const REMINDER_TYPE_LABELS: Record<ReminderType, string> = {
  EXAM: 'Prova',
  REVIEW: 'Revisão',
  DELIVERY: 'Entrega',
  LIST: 'Lista',
};

/**
 * Rich frontend domain entity:
 * encapsulates display rules and behaviors (returning TSX with pt-BR user copy).
 */
export class Reminder {
  public readonly id: string;
  public readonly studentId: string;
  public readonly title: string;
  public readonly description: string;
  public readonly courseName: string | null;
  public readonly type: ReminderType;
  public readonly scheduledFor: string;
  public readonly scheduledDate: Date;
  public readonly completed: boolean;
  public readonly createdAt: string;
  public readonly updatedAt: string | null;

  constructor(dto: ReminderDTO) {
    this.id = dto.id;
    this.studentId = dto.studentId;
    this.title = dto.title;
    this.description = dto.description;
    this.courseName = dto.courseName ?? null;
    this.type = dto.type;
    this.scheduledFor = dto.scheduledFor;
    this.scheduledDate = new Date(dto.scheduledFor);
    this.completed = dto.completed;
    this.createdAt = dto.createdAt;
    this.updatedAt = dto.updatedAt ?? null;
  }

  daysRemaining(reference: Date = new Date()): number {
    const startOfToday = new Date(
      reference.getFullYear(),
      reference.getMonth(),
      reference.getDate()
    );
    const startOfDueDate = new Date(
      this.scheduledDate.getFullYear(),
      this.scheduledDate.getMonth(),
      this.scheduledDate.getDate()
    );
    const diffMs = startOfDueDate.getTime() - startOfToday.getTime();
    return Math.round(diffMs / (1000 * 60 * 60 * 24));
  }

  isOverdue(reference: Date = new Date()): boolean {
    if (this.completed) return false;
    return this.daysRemaining(reference) < 0;
  }

  renderDueLabel(reference: Date = new Date()): string {
    if (this.completed) return 'Concluído';
    const days = this.daysRemaining(reference);
    if (days < 0) {
      const absDays = Math.abs(days);
      return absDays === 1 ? 'Atrasado há 1 dia' : `Atrasado há ${absDays} dias`;
    }
    if (days === 0) return 'Hoje';
    if (days === 1) return 'Amanhã';
    return `Em ${days} dias`;
  }

  renderTypeBadge(): ReactNode {
    switch (this.type) {
      case 'EXAM':
        return (
          <Badge variant="red" icon={AlertTriangle}>
            Prova
          </Badge>
        );
      case 'REVIEW':
        return (
          <Badge variant="purple" icon={RefreshCw}>
            Revisão
          </Badge>
        );
      case 'DELIVERY':
        return (
          <Badge variant="yellow" icon={PackageCheck}>
            Entrega
          </Badge>
        );
      case 'LIST':
        return (
          <Badge variant="blue" icon={ClipboardList}>
            Lista
          </Badge>
        );
    }
  }

  renderStatusBadge(reference: Date = new Date()): ReactNode {
    if (this.completed) {
      return (
        <Badge variant="green" icon={CheckCircle2}>
          Concluído
        </Badge>
      );
    }
    const overdue = this.isOverdue(reference);
    return (
      <Badge variant={overdue ? 'red' : 'yellow'} icon={CalendarClock}>
        {this.renderDueLabel(reference)}
      </Badge>
    );
  }
}
