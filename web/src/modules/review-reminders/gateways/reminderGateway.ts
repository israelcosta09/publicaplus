import { httpClient } from '@shared/api/httpClient';
import {
  Reminder,
  type ReminderDTO,
  type ReminderType,
} from '@modules/review-reminders/entities/Reminder';

export interface ReminderFilters {
  type?: ReminderType;
  completed?: boolean;
}

export interface CreateReminderPayload {
  title: string;
  description: string;
  courseName?: string | null;
  type: ReminderType;
  scheduledFor: string;
}

export interface UpdateReminderPayload {
  title: string;
  description: string;
  courseName?: string | null;
  type: ReminderType;
  scheduledFor: string;
  completed: boolean;
}

export async function listReminders(filters?: ReminderFilters): Promise<Reminder[]> {
  const params: Record<string, unknown> = {};
  if (filters?.type) params.type = filters.type;
  if (typeof filters?.completed === 'boolean') params.completed = filters.completed;

  const dtos = await httpClient.get<ReminderDTO[]>('/reminders', params);
  return dtos.map((dto) => new Reminder(dto));
}

export async function getReminderById(id: string): Promise<Reminder> {
  const dto = await httpClient.get<ReminderDTO>(
    `/reminders/${encodeURIComponent(id)}`
  );
  return new Reminder(dto);
}

export async function createReminder(
  payload: CreateReminderPayload
): Promise<Reminder> {
  const dto = await httpClient.post<ReminderDTO, CreateReminderPayload>('/reminders', {
    title: payload.title,
    description: payload.description,
    courseName: payload.courseName ?? null,
    type: payload.type,
    scheduledFor: payload.scheduledFor,
  });
  return new Reminder(dto);
}

export async function updateReminder(
  id: string,
  payload: UpdateReminderPayload
): Promise<Reminder> {
  const dto = await httpClient.put<ReminderDTO, UpdateReminderPayload>(
    '/reminders',
    id,
    {
      title: payload.title,
      description: payload.description,
      courseName: payload.courseName ?? null,
      type: payload.type,
      scheduledFor: payload.scheduledFor,
      completed: payload.completed,
    }
  );
  return new Reminder(dto);
}

export async function deleteReminder(id: string): Promise<void> {
  await httpClient.delete('/reminders', id);
}

export const reminderGateway = {
  listReminders,
  getReminderById,
  createReminder,
  updateReminder,
  deleteReminder,
};
