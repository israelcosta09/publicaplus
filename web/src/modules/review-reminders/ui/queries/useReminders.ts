import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import {
  reminderGateway,
  type CreateReminderPayload,
  type ReminderFilters,
  type UpdateReminderPayload,
} from '@modules/review-reminders/gateways/reminderGateway';

export const REMINDERS_QUERY_KEY = ['reminders'] as const;

export function useReminders(filters?: ReminderFilters) {
  return useQuery({
    queryKey: [...REMINDERS_QUERY_KEY, filters ?? {}],
    queryFn: () => reminderGateway.listReminders(filters),
  });
}

export function useReminder(id: string) {
  return useQuery({
    queryKey: [...REMINDERS_QUERY_KEY, id],
    queryFn: () => reminderGateway.getReminderById(id),
    enabled: Boolean(id),
  });
}

export function useCreateReminder() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (payload: CreateReminderPayload) =>
      reminderGateway.createReminder(payload),
    onSuccess: () => {
      void queryClient.invalidateQueries({ queryKey: REMINDERS_QUERY_KEY });
    },
  });
}

export function useUpdateReminder() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: ({
      id,
      payload,
    }: {
      id: string;
      payload: UpdateReminderPayload;
    }) => reminderGateway.updateReminder(id, payload),
    onSuccess: () => {
      void queryClient.invalidateQueries({ queryKey: REMINDERS_QUERY_KEY });
    },
  });
}

export function useDeleteReminder() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (id: string) => reminderGateway.deleteReminder(id),
    onSuccess: () => {
      void queryClient.invalidateQueries({ queryKey: REMINDERS_QUERY_KEY });
    },
  });
}
