import { axiosInstance, httpClient } from '@shared/api/httpClient';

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

  async startPreparationWithFiles(
    courseCode: string,
    concepts: string[],
    files: File[]
  ): Promise<CoursePreparationStatus> {
    const form = new FormData();
    form.append('courseCode', courseCode);
    for (const concept of concepts) {
      form.append('concepts', concept);
    }
    for (const file of files) {
      form.append('files', file);
    }
    const response = await axiosInstance.post<CoursePreparationStatus>(
      '/notebook/preparations/from-files',
      form,
      { headers: { 'Content-Type': 'multipart/form-data' } }
    );
    return response.data;
  },

  async getStatus(courseCode: string): Promise<CoursePreparationStatus> {
    return httpClient.get<CoursePreparationStatus>(
      `/notebook/preparations/${encodeURIComponent(courseCode)}`
    );
  },
};
