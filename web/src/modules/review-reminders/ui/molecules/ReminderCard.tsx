import {
  BookOpen,
  CalendarClock,
  CheckCircle2,
  Pencil,
  Trash2,
} from 'lucide-react';
import { Button } from '@shared/ui/atoms/Button';
import type { Reminder } from '@modules/review-reminders/entities/Reminder';

export interface ReminderCardProps {
  reminder: Reminder;
  onComplete?: (reminder: Reminder) => void;
  onEdit?: (reminder: Reminder) => void;
  onDelete?: (id: string) => void;
  isUpdating?: boolean;
  isDeleting?: boolean;
}

export function ReminderCard({
  reminder,
  onComplete,
  onEdit,
  onDelete,
  isUpdating = false,
  isDeleting = false,
}: ReminderCardProps) {
  const isCompleted = reminder.completed;
  const overdue = reminder.isOverdue();

  return (
    <article
      className={`rounded-xl border border-notebook-rule bg-white/85 p-4 shadow-sm backdrop-blur-[1px] transition-shadow hover:shadow-md ${
        isCompleted ? 'opacity-75' : ''
      }`}
    >
      <div className="flex flex-wrap items-start justify-between gap-2">
        <div className="flex flex-wrap items-center gap-2">
          {reminder.renderTypeBadge()}
          <span
            className={`inline-flex items-center gap-1 rounded-full border px-2.5 py-0.5 text-xs font-medium ${
              isCompleted
                ? 'border-emerald-200 bg-emerald-50 text-emerald-700'
                : overdue
                  ? 'border-red-200 bg-red-50 text-red-700'
                  : 'border-amber-300 bg-amber-50 text-amber-800'
            }`}
          >
            <CalendarClock className="h-3.5 w-3.5 shrink-0" aria-hidden="true" />
            {reminder.renderDueLabel()}
          </span>
        </div>

        {reminder.courseName && (
          <span className="inline-flex items-center gap-1 text-xs font-medium text-notebook-graphite">
            <BookOpen className="h-3.5 w-3.5 shrink-0" aria-hidden="true" />
            {reminder.courseName}
          </span>
        )}
      </div>

      <h3
        className={`mt-3 text-base font-semibold text-notebook-ink ${
          isCompleted ? 'line-through' : ''
        }`}
      >
        {reminder.title}
      </h3>

      {reminder.description && (
        <p className="mt-1 text-sm text-notebook-graphite">
          {reminder.description}
        </p>
      )}

      <div className="mt-4 flex items-center justify-end gap-2">
        {!isCompleted && onComplete && (
          <Button
            variant="secondary"
            size="sm"
            icon={CheckCircle2}
            disabled={isUpdating || isDeleting}
            onClick={() => onComplete(reminder)}
          >
            Concluir
          </Button>
        )}

        {onEdit && (
          <Button
            variant="ghost"
            size="sm"
            icon={Pencil}
            aria-label="Editar lembrete"
            disabled={isUpdating || isDeleting}
            onClick={() => onEdit(reminder)}
          >
            Editar
          </Button>
        )}

        {onDelete && (
          <Button
            variant="ghost"
            size="sm"
            icon={Trash2}
            aria-label={`Excluir lembrete ${reminder.title}`}
            disabled={isUpdating || isDeleting}
            onClick={() => onDelete(reminder.id)}
            className="text-red-600 hover:bg-red-50 hover:text-red-700"
          >
            Excluir
          </Button>
        )}
      </div>
    </article>
  );
}
