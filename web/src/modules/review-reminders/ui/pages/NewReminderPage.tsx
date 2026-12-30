import { useNavigate } from '@tanstack/react-router';
import { BellPlus } from 'lucide-react';
import { useCreateReminder } from '@modules/review-reminders/ui/queries/useReminders';
import { NewReminderForm } from '@modules/review-reminders/ui/organisms/NewReminderForm';

export function NewReminderPage() {
  const navigate = useNavigate();
  const createMutation = useCreateReminder();

  return (
    <section className="mx-auto max-w-2xl space-y-6">
      <header className="flex items-center gap-3">
        <div className="flex h-10 w-10 items-center justify-center rounded-xl bg-blue-100 text-notebook-accent">
          <BellPlus className="h-5 w-5" aria-hidden="true" />
        </div>
        <div>
          <h1 className="text-2xl font-bold text-notebook-ink">
            Novo Lembrete
          </h1>
          <p className="text-sm text-notebook-graphite">
            Registre uma prova, revisão, entrega ou lista de exercícios.
          </p>
        </div>
      </header>

      <NewReminderForm
        isSubmitting={createMutation.isPending}
        onCancel={() => void navigate({ to: '/reminders' })}
        onSubmit={(payload) => {
          createMutation.mutate(payload, {
            onSuccess: () => {
              void navigate({ to: '/reminders' });
            },
          });
        }}
      />
    </section>
  );
}
