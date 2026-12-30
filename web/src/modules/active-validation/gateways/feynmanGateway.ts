import { httpClient } from '@shared/api/httpClient';
import { FeynmanSessionEntity } from '@modules/active-validation/entities/FeynmanSessionEntity';

export const feynmanGateway = {
  async listSessions(courseCode?: string): Promise<FeynmanSessionEntity[]> {
    const params = courseCode ? { courseCode } : undefined;
    // eslint-disable-next-line @typescript-eslint/no-explicit-any
    const rawList = await httpClient.get<any[]>('/feynman/sessions', params);
    return (Array.isArray(rawList) ? rawList : []).map((item) =>
      FeynmanSessionEntity.fromRaw(item)
    );
  },

  async createSession(
    courseCode: string,
    conceptTitle: string,
    studentExplanation: string
  ): Promise<FeynmanSessionEntity> {
    // eslint-disable-next-line @typescript-eslint/no-explicit-any
    const raw = await httpClient.post<any, Record<string, unknown>>(
      '/feynman/sessions',
      { courseCode, conceptTitle, studentExplanation }
    );
    return FeynmanSessionEntity.fromRaw(raw);
  },

  async evaluateSession(
    id: string,
    studentExplanation: string,
    withConsultation = false
  ): Promise<FeynmanSessionEntity> {
    // eslint-disable-next-line @typescript-eslint/no-explicit-any
    const raw = await httpClient.post<any, Record<string, unknown>>(
      `/feynman/sessions/${encodeURIComponent(id)}/evaluations`,
      { studentExplanation, withConsultation }
    );
    return FeynmanSessionEntity.fromRaw(raw);
  },

  async deleteSession(id: string): Promise<void> {
    await httpClient.delete('/feynman/sessions', id);
  },
};
