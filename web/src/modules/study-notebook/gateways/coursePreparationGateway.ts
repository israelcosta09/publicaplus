import { httpClient } from '@shared/api/httpClient';

export interface CoursePreparationStatus {
  courseCode: string;
  status: 'PREPARING' | 'READY' | 'FAILED';
  completedTasks: number;
  totalTasks: number;
  percentage: number;
  currentStep: string;
}

export const coursePreparationGateway = {
  async startPreparation(
    courseCode: string,
    concepts: string[]
  ): Promise<CoursePreparationStatus> {
    return httpClient.post<
      CoursePreparationStatus,
      { courseCode: string; concepts: string[] }
    >('/notebook/preparations', { courseCode, concepts });
  },

  async getStatus(courseCode: string): Promise<CoursePreparationStatus> {
    return httpClient.get<CoursePreparationStatus>(
      `/notebook/preparations/${encodeURIComponent(courseCode)}`
    );
  },
};
