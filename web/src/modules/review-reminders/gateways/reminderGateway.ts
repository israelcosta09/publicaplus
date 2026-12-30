import {
  Reminder,
  type ReminderDTO,
  type ReminderType,
} from '@modules/review-reminders/entities/Reminder';

const BASE_URL =
  import.meta.env.VITE_API_BASE_URL ?? 'http://localhost:8080/api/v1';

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

const nowIso = new Date().toISOString();

let fallbackStore: ReminderDTO[] = [
  {
    id: 'rem-1',
    studentId: 'student-local',
    title: 'P1 de Cálculo Diferencial e Integral I',
    courseName: 'Cálculo I',
    type: 'EXAM',
    completed: false,
    scheduledFor: new Date(Date.now() + 9 * 24 * 60 * 60 * 1000).toISOString(),
    description: 'Revisar Limites Fundamentais e Regra da Cadeia.',
    createdAt: nowIso,
    updatedAt: null,
  },
  {
    id: 'rem-2',
    studentId: 'student-local',
    title: 'Lista 02 — Estruturas de Dados Lineares',
    courseName: 'Estruturas de Dados',
    type: 'LIST',
    completed: false,
    scheduledFor: new Date(Date.now() + 1 * 24 * 60 * 60 * 1000).toISOString(),
    description: 'Exercícios 4 a 9 marcados como pendência no OCR.',
    createdAt: nowIso,
    updatedAt: null,
  },
  {
    id: 'rem-3',
    studentId: 'student-local',
    title: 'Entrega do Relatório de Laboratório 01',
    courseName: 'Física Experimental I',
    type: 'DELIVERY',
    completed: false,
    scheduledFor: new Date(Date.now() - 2 * 24 * 60 * 60 * 1000).toISOString(),
    description: 'Incluir propagação de erros e gráfico linearizado.',
    createdAt: nowIso,
    updatedAt: null,
  },
  {
    id: 'rem-4',
    studentId: 'student-local',
    title: 'Revisão Feynman — Teorema de Gauss',
    courseName: 'Física III',
    type: 'REVIEW',
    completed: true,
    scheduledFor: new Date(Date.now() - 1 * 24 * 60 * 60 * 1000).toISOString(),
    description: '',
    createdAt: nowIso,
    updatedAt: nowIso,
  },
];

function buildHeaders(token?: string | null, hasBody = false): Headers {
  const headers = new Headers();
  if (hasBody) {
    headers.set('Content-Type', 'application/json');
  }
  if (token) {
    headers.set('Authorization', `Bearer ${token}`);
  }
  return headers;
}

function applyFilters(
  items: ReminderDTO[],
  filters?: ReminderFilters
): ReminderDTO[] {
  if (!filters) return items;
  return items.filter((item) => {
    if (filters.type && item.type !== filters.type) return false;
    if (
      typeof filters.completed === 'boolean' &&
      item.completed !== filters.completed
    ) {
      return false;
    }
    return true;
  });
}

export async function listReminders(
  token?: string | null,
  filters?: ReminderFilters
): Promise<Reminder[]> {
  const params = new URLSearchParams();
  if (filters?.type) params.set('type', filters.type);
  if (typeof filters?.completed === 'boolean') {
    params.set('completed', String(filters.completed));
  }
  const query = params.toString();
  const url = `${BASE_URL}/reminders${query ? `?${query}` : ''}`;

  try {
    const response = await fetch(url, {
      method: 'GET',
      headers: buildHeaders(token),
    });
    if (!response.ok) {
      throw new Error(`HTTP ${response.status}`);
    }
    const dtos = (await response.json()) as ReminderDTO[];
    return dtos.map((dto) => new Reminder(dto));
  } catch {
    return applyFilters(fallbackStore, filters).map((dto) => new Reminder(dto));
  }
}

export async function getReminderById(
  token: string | null | undefined,
  id: string
): Promise<Reminder> {
  try {
    const response = await fetch(
      `${BASE_URL}/reminders/${encodeURIComponent(id)}`,
      {
        method: 'GET',
        headers: buildHeaders(token),
      }
    );
    if (!response.ok) {
      throw new Error(`HTTP ${response.status}`);
    }
    const dto = (await response.json()) as ReminderDTO;
    return new Reminder(dto);
  } catch {
    const found = fallbackStore.find((item) => item.id === id);
    if (!found) {
      throw new Error(`Reminder ${id} not found`);
    }
    return new Reminder(found);
  }
}

export async function createReminder(
  token: string | null | undefined,
  payload: CreateReminderPayload
): Promise<Reminder> {
  const body = {
    title: payload.title,
    description: payload.description,
    courseName: payload.courseName ?? null,
    type: payload.type,
    scheduledFor: payload.scheduledFor,
  };

  try {
    const response = await fetch(`${BASE_URL}/reminders`, {
      method: 'POST',
      headers: buildHeaders(token, true),
      body: JSON.stringify(body),
    });
    if (!response.ok) {
      throw new Error(`HTTP ${response.status}`);
    }
    const dto = (await response.json()) as ReminderDTO;
    return new Reminder(dto);
  } catch {
    const created: ReminderDTO = {
      id: `rem-${Date.now()}`,
      studentId: 'student-local',
      ...body,
      completed: false,
      createdAt: new Date().toISOString(),
      updatedAt: null,
    };
    fallbackStore = [created, ...fallbackStore];
    return new Reminder(created);
  }
}

export async function updateReminder(
  token: string | null | undefined,
  id: string,
  payload: UpdateReminderPayload
): Promise<Reminder> {
  const body: UpdateReminderPayload = {
    title: payload.title,
    description: payload.description,
    courseName: payload.courseName ?? null,
    type: payload.type,
    scheduledFor: payload.scheduledFor,
    completed: payload.completed,
  };

  try {
    const response = await fetch(
      `${BASE_URL}/reminders/${encodeURIComponent(id)}`,
      {
        method: 'PUT',
        headers: buildHeaders(token, true),
        body: JSON.stringify(body),
      }
    );
    if (!response.ok) {
      throw new Error(`HTTP ${response.status}`);
    }
    const dto = (await response.json()) as ReminderDTO;
    return new Reminder(dto);
  } catch {
    let updatedDto: ReminderDTO | undefined;
    fallbackStore = fallbackStore.map((item) => {
      if (item.id !== id) return item;
      updatedDto = {
        ...item,
        ...body,
        updatedAt: new Date().toISOString(),
      };
      return updatedDto;
    });
    if (!updatedDto) {
      throw new Error(`Reminder ${id} not found`);
    }
    return new Reminder(updatedDto);
  }
}

export async function deleteReminder(
  token: string | null | undefined,
  id: string
): Promise<void> {
  try {
    const response = await fetch(
      `${BASE_URL}/reminders/${encodeURIComponent(id)}`,
      {
        method: 'DELETE',
        headers: buildHeaders(token),
      }
    );
    if (!response.ok) {
      throw new Error(`HTTP ${response.status}`);
    }
  } catch {
    fallbackStore = fallbackStore.filter((item) => item.id !== id);
  }
}

export const reminderGateway = {
  listReminders,
  getReminderById,
  createReminder,
  updateReminder,
  deleteReminder,
};
