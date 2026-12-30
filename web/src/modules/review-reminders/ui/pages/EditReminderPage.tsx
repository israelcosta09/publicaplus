import { useNavigate, useParams } from '@tanstack/react-router';
import { Pencil } from 'lucide-react';
import { Button } from '@shared/ui/atoms/Button';
import {
  useReminder,
  useUpdateReminder,
} from '@modules/review-reminders/ui/queries/useReminders';
import { NewReminderForm } from '@modules/review-reminders/ui/organisms/NewReminderForm';

export function EditReminderPage() {
  const navigate = useNavigate();
  const { id } = useParams({ from: '/reminders/$id/edit' });
  const { data: reminder, isLoading, isError } = useReminder(id);
  const updateMutation = useUpdateReminder();

  return (
    <section className="mx-auto max-w-2xl space-y-6">
      <header className="flex items-center gap-3">
        <div className="flex h-10 w-10 items-center justify-center rounded-xl bg-blue-100 text-notebook-accent">
          <Pencil className="h-5 w-5" aria-hidden="true" />
        </div>
        <div>
          <h1 className="text-2xl font-bold text-notebook-ink">
            Editar Lembrete
          </h1>
          <p className="text-sm text-notebook-graphite">
            Atualize título, disciplina, data, tipo ou descrição do lembrete.
          </p>
        </div>
      </header>

      {isLoading ? (
        <p className="text-sm text-notebook-graphite">
          Carregando lembrete...
        </p>
      ) : isError || !reminder ? (
        <div className="space-y-4 rounded-xl border border-notebook-rule bg-white/90 p-6">
          <p className="text-sm text-red-700">
            Não foi possível encontrar este lembrete.
          </p>
          <Button
            variant="secondary"
            onClick={() => void navigate({ to: '/reminders' })}
          >
            Voltar ao Mural
          </Button>
        </div>
      ) : (
        <NewReminderForm
          key={reminder.id}
          initialReminder={reminder}
          submitLabel="Salvar Alterações"
          isSubmitting={updateMutation.isPending}
          onCancel={() => void navigate({ to: '/reminders' })}
          onSubmit={(payload) => {
            updateMutation.mutate(
              {
                id: reminder.id,
                payload: {
                  ...payload,
                  completed: reminder.completed,
                },
              },
              {
                onSuccess: () => {
                  void navigate({ to: '/reminders' });
                },
              }
            );
          }}
        />
      )}
    </section>
  );
}
