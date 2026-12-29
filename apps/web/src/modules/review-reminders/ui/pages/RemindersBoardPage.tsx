import { Bell, Plus } from 'lucide-react';
import { Button } from '@shared/ui/atoms/Button';
import {
  useCompleteReminder,
  useReminders,
} from '@modules/review-reminders/ui/queries/useReminders';
import { ReminderCard } from '@modules/review-reminders/ui/molecules/ReminderCard';

export function RemindersBoardPage() {
  const { data: reminders = [], isLoading } = useReminders();
  const completeMutation = useCompleteReminder();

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
              Provas, entregas de listas e revisões espaçadas do semestre.
            </p>
          </div>
        </div>

        <Button icon={Plus}>Novo lembrete</Button>
      </header>

      {isLoading ? (
        <p className="text-sm text-notebook-graphite">Carregando lembretes...</p>
      ) : (
        <div className="grid gap-4 md:grid-cols-2">
          {reminders.map((reminder) => (
            <ReminderCard
              key={reminder.id}
              reminder={reminder}
              isCompleting={completeMutation.isPending}
              onComplete={(id) => completeMutation.mutate(id)}
            />
          ))}
        </div>
      )}
    </section>
  );
}
