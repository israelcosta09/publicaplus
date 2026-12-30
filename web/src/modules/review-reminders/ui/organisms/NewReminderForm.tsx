import { useState, type FormEvent } from 'react';
import {
  AlertTriangle,
  ClipboardList,
  PackageCheck,
  RefreshCw,
  Save,
  X,
  type LucideIcon,
} from 'lucide-react';
import { Button } from '@shared/ui/atoms/Button';
import type {
  Reminder,
  ReminderType,
} from '@modules/review-reminders/entities/Reminder';
import type { CreateReminderPayload } from '@modules/review-reminders/gateways/reminderGateway';

export interface NewReminderFormProps {
  initialReminder?: Reminder;
  submitLabel?: string;
  onSubmit: (payload: CreateReminderPayload) => void;
  onCancel: () => void;
  isSubmitting?: boolean;
}

interface TypeOption {
  value: ReminderType;
  label: string;
  icon: LucideIcon;
  activeClass: string;
}

const TYPE_OPTIONS: TypeOption[] = [
  {
    value: 'EXAM',
    label: 'Prova',
    icon: AlertTriangle,
    activeClass: 'border-red-400 bg-red-50 text-red-700 ring-2 ring-red-200',
  },
  {
    value: 'REVIEW',
    label: 'Revisão',
    icon: RefreshCw,
    activeClass:
      'border-purple-400 bg-purple-50 text-purple-700 ring-2 ring-purple-200',
  },
  {
    value: 'DELIVERY',
    label: 'Entrega',
    icon: PackageCheck,
    activeClass:
      'border-amber-400 bg-amber-50 text-amber-800 ring-2 ring-amber-200',
  },
  {
    value: 'LIST',
    label: 'Lista',
    icon: ClipboardList,
    activeClass: 'border-blue-400 bg-blue-50 text-blue-700 ring-2 ring-blue-200',
  },
];

function toDateTimeLocal(isoDate?: string): string {
  const date = isoDate
    ? new Date(isoDate)
    : new Date(Date.now() + 24 * 60 * 60 * 1000);
  if (!isoDate) {
    date.setMinutes(0, 0, 0);
  }
  const offsetMs = date.getTimezoneOffset() * 60 * 1000;
  return new Date(date.getTime() - offsetMs).toISOString().slice(0, 16);
}

export function NewReminderForm({
  initialReminder,
  submitLabel,
  onSubmit,
  onCancel,
  isSubmitting = false,
}: NewReminderFormProps) {
  const [title, setTitle] = useState(initialReminder?.title ?? '');
  const [courseName, setCourseName] = useState(
    initialReminder?.courseName ?? ''
  );
  const [scheduledForLocal, setScheduledForLocal] = useState(() =>
    toDateTimeLocal(initialReminder?.scheduledFor)
  );
  const [type, setType] = useState<ReminderType>(
    initialReminder?.type ?? 'EXAM'
  );
  const [description, setDescription] = useState(
    initialReminder?.description ?? ''
  );
  const resolvedSubmitLabel =
    submitLabel ?? (initialReminder ? 'Salvar Alterações' : 'Salvar Lembrete');

  function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const trimmedTitle = title.trim();
    if (!trimmedTitle || !scheduledForLocal) return;

    const scheduledFor = new Date(scheduledForLocal).toISOString();
    onSubmit({
      title: trimmedTitle,
      courseName: courseName.trim() || null,
      type,
      scheduledFor,
      description: description.trim(),
    });
  }

  return (
    <form
      onSubmit={handleSubmit}
      className="space-y-6 rounded-xl border border-notebook-rule bg-white/90 p-6 shadow-sm backdrop-blur-[1px]"
    >
      <div className="space-y-1.5">
        <label
          htmlFor="reminder-title"
          className="block text-sm font-semibold text-notebook-ink"
        >
          Título
        </label>
        <input
          id="reminder-title"
          type="text"
          required
          value={title}
          onChange={(e) => setTitle(e.target.value)}
          placeholder="Ex.: P1 de Cálculo Diferencial e Integral I"
          className="w-full rounded-lg border border-slate-300 bg-white px-3.5 py-2.5 text-sm text-notebook-ink placeholder:text-slate-400 focus:border-notebook-accent focus:outline-none focus:ring-2 focus:ring-notebook-accent/30"
        />
      </div>

      <div className="space-y-1.5">
        <label
          htmlFor="reminder-course-name"
          className="block text-sm font-semibold text-notebook-ink"
        >
          Disciplina (opcional)
        </label>
        <input
          id="reminder-course-name"
          type="text"
          value={courseName}
          onChange={(e) => setCourseName(e.target.value)}
          placeholder="Ex.: Cálculo I"
          className="w-full rounded-lg border border-slate-300 bg-white px-3.5 py-2.5 text-sm text-notebook-ink placeholder:text-slate-400 focus:border-notebook-accent focus:outline-none focus:ring-2 focus:ring-notebook-accent/30"
        />
      </div>

      <div className="space-y-1.5">
        <label
          htmlFor="reminder-due-date"
          className="block text-sm font-semibold text-notebook-ink"
        >
          Data e Hora
        </label>
        <input
          id="reminder-due-date"
          type="datetime-local"
          required
          value={scheduledForLocal}
          onChange={(e) => setScheduledForLocal(e.target.value)}
          className="w-full rounded-lg border border-slate-300 bg-white px-3.5 py-2.5 text-sm text-notebook-ink focus:border-notebook-accent focus:outline-none focus:ring-2 focus:ring-notebook-accent/30 sm:max-w-xs"
        />
      </div>

      <fieldset className="space-y-2">
        <legend className="text-sm font-semibold text-notebook-ink">
          Tipo
        </legend>
        <div className="grid grid-cols-2 gap-3 sm:grid-cols-4">
          {TYPE_OPTIONS.map((option) => {
            const Icon = option.icon;
            const isSelected = type === option.value;
            return (
              <button
                key={option.value}
                type="button"
                aria-pressed={isSelected}
                onClick={() => setType(option.value)}
                className={`flex items-center justify-center gap-2 rounded-xl border px-3 py-2.5 text-sm font-medium transition-all ${
                  isSelected
                    ? option.activeClass
                    : 'border-slate-300 bg-white text-notebook-graphite hover:bg-slate-50'
                }`}
              >
                <Icon className="h-4 w-4 shrink-0" aria-hidden="true" />
                {option.label}
              </button>
            );
          })}
        </div>
      </fieldset>

      <div className="space-y-1.5">
        <label
          htmlFor="reminder-description"
          className="block text-sm font-semibold text-notebook-ink"
        >
          Descrição
        </label>
        <textarea
          id="reminder-description"
          rows={4}
          value={description}
          onChange={(e) => setDescription(e.target.value)}
          placeholder="Tópicos para revisar, sala da prova ou detalhes da entrega..."
          className="w-full rounded-lg border border-slate-300 bg-white px-3.5 py-2.5 text-sm text-notebook-ink placeholder:text-slate-400 focus:border-notebook-accent focus:outline-none focus:ring-2 focus:ring-notebook-accent/30"
        />
      </div>

      <div className="flex flex-wrap items-center justify-end gap-3 border-t border-notebook-rule/70 pt-4">
        <Button
          variant="secondary"
          icon={X}
          onClick={onCancel}
          disabled={isSubmitting}
        >
          Cancelar
        </Button>
        <Button
          type="submit"
          variant="primary"
          icon={Save}
          disabled={isSubmitting || !title.trim()}
        >
          {isSubmitting ? 'Salvando...' : resolvedSubmitLabel}
        </Button>
      </div>
    </form>
  );
}
