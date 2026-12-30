import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import {
  reminderGateway,
  type CreateReminderPayload,
  type ReminderFilters,
  type UpdateReminderPayload,
} from '@modules/review-reminders/gateways/reminderGateway';

export const REMINDERS_QUERY_KEY = ['reminders'] as const;

export function useReminders(
  filters?: ReminderFilters,
  token?: string | null
) {
  return useQuery({
    queryKey: [...REMINDERS_QUERY_KEY, filters ?? {}],
    queryFn: () => reminderGateway.listReminders(token, filters),
  });
}

export function useReminder(id: string, token?: string | null) {
  return useQuery({
    queryKey: [...REMINDERS_QUERY_KEY, id],
    queryFn: () => reminderGateway.getReminderById(token, id),
    enabled: Boolean(id),
  });
}

export function useCreateReminder(token?: string | null) {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (payload: CreateReminderPayload) =>
      reminderGateway.createReminder(token, payload),
    onSuccess: () => {
      void queryClient.invalidateQueries({ queryKey: REMINDERS_QUERY_KEY });
    },
  });
}

export function useUpdateReminder(token?: string | null) {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: ({
      id,
      payload,
    }: {
      id: string;
      payload: UpdateReminderPayload;
    }) => reminderGateway.updateReminder(token, id, payload),
    onSuccess: () => {
      void queryClient.invalidateQueries({ queryKey: REMINDERS_QUERY_KEY });
    },
  });
}

export function useDeleteReminder(token?: string | null) {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (id: string) => reminderGateway.deleteReminder(token, id),
    onSuccess: () => {
      void queryClient.invalidateQueries({ queryKey: REMINDERS_QUERY_KEY });
    },
  });
}
