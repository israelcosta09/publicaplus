import { useState } from 'react';
import { useNavigate } from '@tanstack/react-router';
import { Bell, CalendarCheck2, Plus } from 'lucide-react';
import { Button } from '@shared/ui/atoms/Button';
import type { ReminderType } from '@modules/review-reminders/entities/Reminder';
import {
  useDeleteReminder,
  useReminders,
  useUpdateReminder,
} from '@modules/review-reminders/ui/queries/useReminders';
import { ReminderCard } from '@modules/review-reminders/ui/molecules/ReminderCard';

type FilterOption = 'ALL' | ReminderType;

const FILTER_TABS: { value: FilterOption; label: string }[] = [
  { value: 'ALL', label: 'Todos' },
  { value: 'EXAM', label: 'Prova' },
  { value: 'REVIEW', label: 'Revisão' },
  { value: 'DELIVERY', label: 'Entrega' },
  { value: 'LIST', label: 'Lista' },
];

export function RemindersBoardPage() {
  const navigate = useNavigate();
  const [selectedFilter, setSelectedFilter] = useState<FilterOption>('ALL');

  const filters =
    selectedFilter === 'ALL' ? undefined : { type: selectedFilter };
  const { data: reminders = [], isLoading } = useReminders(filters);
  const updateMutation = useUpdateReminder();
  const deleteMutation = useDeleteReminder();

  return (
    <section className="space-y-6">
      <header className="flex flex-wrap items-center justify-between gap-4">
        <div className="flex items-center gap-3">
          <div className="flex h-10 w-10 items-center justify-center rounded-xl bg-blue-100 text-notebook-accent">
            <Bell className="h-5 w-5" aria-hidden="true" />
          </div>
          <div>
            <h1 className="text-2xl font-bold text-notebook-ink">
              Mural de Lembretes
            </h1>
            <p className="text-sm text-notebook-graphite">
              Provas, revisões, entregas e listas do semestre.
            </p>
          </div>
        </div>

        <Button
          icon={Plus}
          onClick={() => void navigate({ to: '/reminders/new' })}
        >
          Novo Lembrete
        </Button>
      </header>

      <nav
        aria-label="Filtrar lembretes por tipo"
        className="flex flex-wrap items-center gap-2"
      >
        {FILTER_TABS.map((tab) => {
          const isActive = selectedFilter === tab.value;
          return (
            <button
              key={tab.value}
              type="button"
              onClick={() => setSelectedFilter(tab.value)}
              className={`rounded-full border px-3.5 py-1.5 text-sm font-medium transition-colors ${
                isActive
                  ? 'border-notebook-accent bg-notebook-accent text-white shadow-sm'
                  : 'border-notebook-rule bg-white/80 text-notebook-graphite hover:bg-white hover:text-notebook-ink'
              }`}
            >
              {tab.label}
            </button>
          );
        })}
      </nav>

      {isLoading ? (
        <p className="text-sm text-notebook-graphite">
          Carregando lembretes...
        </p>
      ) : reminders.length === 0 ? (
        <div className="flex flex-col items-center justify-center rounded-xl border border-dashed border-notebook-rule bg-white/70 px-6 py-12 text-center">
          <div className="flex h-12 w-12 items-center justify-center rounded-full bg-blue-50 text-notebook-accent">
            <CalendarCheck2 className="h-6 w-6" aria-hidden="true" />
          </div>
          <h2 className="mt-3 text-base font-semibold text-notebook-ink">
            Nenhum lembrete encontrado
          </h2>
          <p className="mt-1 max-w-sm text-sm text-notebook-graphite">
            Adicione provas, revisões ou entregas para acompanhar seus prazos no
            caderno.
          </p>
          <Button
            className="mt-4"
            icon={Plus}
            onClick={() => void navigate({ to: '/reminders/new' })}
          >
            Novo Lembrete
          </Button>
        </div>
      ) : (
        <div className="grid gap-4 md:grid-cols-2">
          {reminders.map((reminder) => (
            <ReminderCard
              key={reminder.id}
              reminder={reminder}
              isUpdating={updateMutation.isPending}
              isDeleting={deleteMutation.isPending}
              onComplete={(item) =>
                updateMutation.mutate({
                  id: item.id,
                  payload: {
                    title: item.title,
                    description: item.description,
                    courseName: item.courseName,
                    type: item.type,
                    scheduledFor: item.scheduledFor,
                    completed: true,
                  },
                })
              }
              onEdit={(item) =>
                void navigate({
                  to: '/reminders/$id/edit',
                  params: { id: item.id },
                })
              }
              onDelete={(id) => deleteMutation.mutate(id)}
            />
          ))}
        </div>
      )}
    </section>
  );
}
