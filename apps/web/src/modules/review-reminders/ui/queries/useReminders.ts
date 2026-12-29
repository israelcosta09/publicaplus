import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import {
  reminderGateway,
  type CreateReminderInput,
} from '@modules/review-reminders/gateways/reminderGateway';

export const REMINDERS_QUERY_KEY = ['reminders'] as const;

export function useReminders() {
  return useQuery({
    queryKey: REMINDERS_QUERY_KEY,
    queryFn: () => reminderGateway.list(),
  });
}

export function useCreateReminder() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (input: CreateReminderInput) => reminderGateway.create(input),
    onSuccess: () => {
      void queryClient.invalidateQueries({ queryKey: REMINDERS_QUERY_KEY });
    },
  });
}

export function useCompleteReminder() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (id: string) => reminderGateway.complete(id),
    onSuccess: () => {
      void queryClient.invalidateQueries({ queryKey: REMINDERS_QUERY_KEY });
    },
  });
}
