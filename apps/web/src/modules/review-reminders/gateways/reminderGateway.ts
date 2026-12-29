import { httpClient } from '@shared/api/httpClient';
import {
  Reminder,
  type ReminderDTO,
  type ReminderType,
} from '@modules/review-reminders/entities/Reminder';

export interface CreateReminderInput {
  title: string;
  courseName: string;
  type: ReminderType;
  dueDateIso: string;
  notes?: string;
}

const FALLBACK_SAMPLE_REMINDERS: ReminderDTO[] = [
  {
    id: 'rem-1',
    title: 'P1 de Cálculo Diferencial e Integral I',
    courseName: 'Cálculo I',
    type: 'EXAM',
    status: 'PENDING',
    dueDateIso: new Date(Date.now() + 3 * 24 * 60 * 60 * 1000).toISOString(),
    notes: 'Revisar Limites Fundamentais e Regra da Cadeia.',
  },
  {
    id: 'rem-2',
    title: 'Lista 02 — Estruturas de Dados Lineares',
    courseName: 'Estruturas de Dados',
    type: 'EXERCISE_LIST',
    status: 'PENDING',
    dueDateIso: new Date(Date.now() + 1 * 24 * 60 * 60 * 1000).toISOString(),
    notes: 'Exercícios 4 a 9 marcados como pendência no OCR.',
  },
  {
    id: 'rem-3',
    title: 'Revisão Feynman — Teorema de Gauss',
    courseName: 'Física III',
    type: 'SPACED_REVIEW',
    status: 'COMPLETED',
    dueDateIso: new Date(Date.now() - 1 * 24 * 60 * 60 * 1000).toISOString(),
  },
];

export const reminderGateway = {
  async list(): Promise<Reminder[]> {
    try {
      const dtos = await httpClient.get<ReminderDTO[]>('/reminders');
      return dtos.map((dto) => new Reminder(dto));
    } catch {
      // Local fallback while backend API is offline
      return FALLBACK_SAMPLE_REMINDERS.map((dto) => new Reminder(dto));
    }
  },

  async create(input: CreateReminderInput): Promise<Reminder> {
    const dto = await httpClient.post<ReminderDTO, Record<string, unknown>>(
      '/reminders',
      {
        title: input.title,
        courseName: input.courseName,
        type: input.type,
        dueDateIso: input.dueDateIso,
        notes: input.notes,
      }
    );
    return new Reminder(dto);
  },

  async complete(id: string): Promise<Reminder> {
    const dto = await httpClient.put<ReminderDTO, Record<string, unknown>>(
      '/reminders',
      id,
      { status: 'COMPLETED' }
    );
    return new Reminder(dto);
  },
};
