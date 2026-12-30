import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { useAuth } from '@shared/auth/authContext';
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
  const { user } = useAuth();
  const effectiveToken = token ?? user?.accessToken ?? null;

  return useQuery({
    queryKey: [...REMINDERS_QUERY_KEY, filters ?? {}, effectiveToken],
    queryFn: () => reminderGateway.listReminders(effectiveToken, filters),
  });
}

export function useReminder(id: string, token?: string | null) {
  const { user } = useAuth();
  const effectiveToken = token ?? user?.accessToken ?? null;

  return useQuery({
    queryKey: [...REMINDERS_QUERY_KEY, id, effectiveToken],
    queryFn: () => reminderGateway.getReminderById(effectiveToken, id),
    enabled: Boolean(id),
  });
}

export function useCreateReminder(token?: string | null) {
  const queryClient = useQueryClient();
  const { user } = useAuth();
  const effectiveToken = token ?? user?.accessToken ?? null;

  return useMutation({
    mutationFn: (payload: CreateReminderPayload) =>
      reminderGateway.createReminder(effectiveToken, payload),
    onSuccess: () => {
      void queryClient.invalidateQueries({ queryKey: REMINDERS_QUERY_KEY });
    },
  });
}

export function useUpdateReminder(token?: string | null) {
  const queryClient = useQueryClient();
  const { user } = useAuth();
  const effectiveToken = token ?? user?.accessToken ?? null;

  return useMutation({
    mutationFn: ({
      id,
      payload,
    }: {
      id: string;
      payload: UpdateReminderPayload;
    }) => reminderGateway.updateReminder(effectiveToken, id, payload),
    onSuccess: () => {
      void queryClient.invalidateQueries({ queryKey: REMINDERS_QUERY_KEY });
    },
  });
}

export function useDeleteReminder(token?: string | null) {
  const queryClient = useQueryClient();
  const { user } = useAuth();
  const effectiveToken = token ?? user?.accessToken ?? null;

  return useMutation({
    mutationFn: (id: string) =>
      reminderGateway.deleteReminder(effectiveToken, id),
    onSuccess: () => {
      void queryClient.invalidateQueries({ queryKey: REMINDERS_QUERY_KEY });
    },
  });
}
