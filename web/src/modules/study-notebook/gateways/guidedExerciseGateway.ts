import { httpClient } from '@shared/api/httpClient';
import { GuidedExerciseEntity } from '@modules/study-notebook/entities/GuidedExerciseEntity';

export const guidedExerciseGateway = {
  async listExercises(
    courseCode: string,
    concept?: string
  ): Promise<GuidedExerciseEntity[]> {
    const params: Record<string, string> = { courseCode };
    if (concept && concept.trim().length > 0) {
      params.concept = concept;
    }

    // eslint-disable-next-line @typescript-eslint/no-explicit-any
    const rawList = await httpClient.get<any[]>('/notebook/exercises', params);
    return (Array.isArray(rawList) ? rawList : []).map((item) =>
      GuidedExerciseEntity.fromRaw(item)
    );
  },

  // eslint-disable-next-line @typescript-eslint/no-explicit-any
  async createExercise(payload: any): Promise<GuidedExerciseEntity> {
    // eslint-disable-next-line @typescript-eslint/no-explicit-any
    const raw = await httpClient.post<any, any>('/notebook/exercises', payload);
    return GuidedExerciseEntity.fromRaw(raw);
  },

  // eslint-disable-next-line @typescript-eslint/no-explicit-any
  async diagnoseExercise(id: string, payload: any): Promise<GuidedExerciseEntity> {
    // eslint-disable-next-line @typescript-eslint/no-explicit-any
    const raw = await httpClient.post<any, any>(
      `/notebook/exercises/${encodeURIComponent(id)}/diagnostics`,
      payload
    );
    return GuidedExerciseEntity.fromRaw(raw);
  },

  async deleteExercise(id: string): Promise<void> {
    await httpClient.delete<void>('/notebook/exercises', id);
  },
};
