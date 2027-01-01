import { httpClient } from '@shared/api/httpClient';

export interface CoursePreparationStep {
  label: string;
  status: 'DONE' | 'IN_PROGRESS' | 'PENDING';
}

export interface CoursePreparationStatus {
  courseCode: string;
  status: 'NOT_STARTED' | 'PREPARING' | 'READY' | 'FAILED';
  completedTasks: number;
  totalTasks: number;
  percentage: number;
  currentStep: string;
  steps?: CoursePreparationStep[];
}

export const coursePreparationGateway = {
  async startPreparation(
    courseCode: string,
    concepts: string[],
    replaceExisting = true,
    sourceText?: string
  ): Promise<CoursePreparationStatus> {
    return httpClient.post<
      CoursePreparationStatus,
      {
        courseCode: string;
        concepts: string[];
        replaceExisting: boolean;
        sourceText?: string;
      }
    >('/notebook/preparations', {
      courseCode,
      concepts,
      replaceExisting,
      sourceText,
    });
  },

  async getStatus(courseCode: string): Promise<CoursePreparationStatus> {
    return httpClient.get<CoursePreparationStatus>(
      `/notebook/preparations/${encodeURIComponent(courseCode)}`
    );
  },
};
