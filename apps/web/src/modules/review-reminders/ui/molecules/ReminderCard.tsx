import { BookOpen, Check } from 'lucide-react';
import { Button } from '@shared/ui/atoms/Button';
import type { Reminder } from '@modules/review-reminders/entities/Reminder';

export interface ReminderCardProps {
  reminder: Reminder;
  onComplete?: (id: string) => void;
  isCompleting?: boolean;
}

export function ReminderCard({
  reminder,
  onComplete,
  isCompleting = false,
}: ReminderCardProps) {
  return (
    <article className="rounded-xl border border-notebook-rule bg-white/85 p-4 shadow-sm backdrop-blur-[1px] transition-shadow hover:shadow-md">
      <div className="flex flex-wrap items-start justify-between gap-2">
        <div className="flex flex-wrap items-center gap-2">
          {reminder.renderTypeBadge()}
          {reminder.renderStatusBadge()}
        </div>

        <span className="inline-flex items-center gap-1 text-xs font-medium text-notebook-graphite">
          <BookOpen className="h-3.5 w-3.5" aria-hidden="true" />
          {reminder.courseName}
        </span>
      </div>

      <h3 className="mt-3 text-base font-semibold text-notebook-ink">
        {reminder.title}
      </h3>

      {reminder.notes && (
        <p className="mt-1 text-sm text-notebook-graphite">{reminder.notes}</p>
      )}

      {reminder.status !== 'COMPLETED' && onComplete && (
        <div className="mt-4 flex justify-end">
          <Button
            variant="secondary"
            size="sm"
            icon={Check}
            disabled={isCompleting}
            onClick={() => onComplete(reminder.id)}
          >
            Marcar como concluído
          </Button>
        </div>
      )}
    </article>
  );
}
