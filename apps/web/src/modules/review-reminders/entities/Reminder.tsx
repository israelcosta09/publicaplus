import type { ReactNode } from 'react';
import {
  AlertTriangle,
  CalendarClock,
  CheckCircle2,
  ClipboardList,
  RefreshCw,
} from 'lucide-react';
import { Badge } from '@shared/ui/atoms/Badge';

export type ReminderType = 'EXAM' | 'EXERCISE_LIST' | 'SPACED_REVIEW';
export type ReminderStatus = 'PENDING' | 'COMPLETED' | 'OVERDUE';

export interface ReminderDTO {
  id: string;
  title: string;
  courseName: string;
  type: ReminderType;
  status: ReminderStatus;
  dueDateIso: string;
  notes?: string;
}

/**
 * Rich frontend domain entity:
 * encapsulates display rules and behaviors (returning TSX with pt-BR user copy).
 */
export class Reminder {
  public readonly id: string;
  public readonly title: string;
  public readonly courseName: string;
  public readonly type: ReminderType;
  public readonly status: ReminderStatus;
  public readonly dueDate: Date;
  public readonly notes?: string;

  constructor(dto: ReminderDTO) {
    this.id = dto.id;
    this.title = dto.title;
    this.courseName = dto.courseName;
    this.type = dto.type;
    this.status = dto.status;
    this.dueDate = new Date(dto.dueDateIso);
    this.notes = dto.notes;
  }

  daysRemaining(reference: Date = new Date()): number {
    const startOfToday = new Date(
      reference.getFullYear(),
      reference.getMonth(),
      reference.getDate()
    );
    const startOfDueDate = new Date(
      this.dueDate.getFullYear(),
      this.dueDate.getMonth(),
      this.dueDate.getDate()
    );
    const diffMs = startOfDueDate.getTime() - startOfToday.getTime();
    return Math.round(diffMs / (1000 * 60 * 60 * 24));
  }

  dueDateLabel(): string {
    const days = this.daysRemaining();
    if (this.status === 'COMPLETED') return 'Concluído';
    if (days < 0) return `Atrasado há ${Math.abs(days)} dia(s)`;
    if (days === 0) return 'Para hoje';
    if (days === 1) return 'Para amanhã';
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
      case 'EXERCISE_LIST':
        return (
          <Badge variant="blue" icon={ClipboardList}>
            Entrega de Lista
          </Badge>
        );
      case 'SPACED_REVIEW':
        return (
          <Badge variant="purple" icon={RefreshCw}>
            Revisão Espaçada
          </Badge>
        );
    }
  }

  renderStatusBadge(): ReactNode {
    if (this.status === 'COMPLETED') {
      return (
        <Badge variant="green" icon={CheckCircle2}>
          Concluído
        </Badge>
      );
    }
    const isOverdue = this.status === 'OVERDUE' || this.daysRemaining() < 0;
    return (
      <Badge variant={isOverdue ? 'red' : 'yellow'} icon={CalendarClock}>
        {this.dueDateLabel()}
      </Badge>
    );
  }
}
