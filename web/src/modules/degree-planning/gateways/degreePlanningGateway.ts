import { axiosInstance, HttpError } from '@shared/api/httpClient';
import {
  DegreePlan,
  type InterdisciplinaryDegree,
} from '../entities/DegreePlan';
import { AcademicSummary } from '../entities/AcademicSummary';
import { AdjustmentHistory } from '../entities/AdjustmentHistory';
import type { PlannedCourseStatus } from '../entities/PlannedCourse';

export type CourseGrade = 'A' | 'B' | 'C' | 'D' | 'F' | 'O';

export interface DegreePlanMetaPayload {
  interdisciplinaryDegree: InterdisciplinaryDegree;
  specificDegree: string;
  currentQuarter: string;
}

export async function getDegreePlan(): Promise<DegreePlan | null> {
  try {
    const response = await axiosInstance.get<any>('/degree-plan');
    return DegreePlan.fromRaw(response.data);
  } catch (error) {
    if (error instanceof HttpError && error.status === 404) {
      return null;
    }
    throw error;
  }
}

export async function createManualDegreePlan(
  payload: DegreePlanMetaPayload
): Promise<DegreePlan> {
  const response = await axiosInstance.post<any>('/degree-plan', {
    interdisciplinaryDegree: payload.interdisciplinaryDegree,
    specificDegree: payload.specificDegree,
    currentQuarter: payload.currentQuarter,
    onboardingMode: 'MANUAL',
  });
  return DegreePlan.fromRaw(response.data);
}

export async function importSigaaPdf(
  file: File,
  meta: DegreePlanMetaPayload
): Promise<DegreePlan> {
  const formData = new FormData();
  formData.append('file', file);
  formData.append('interdisciplinaryDegree', meta.interdisciplinaryDegree);
  formData.append('specificDegree', meta.specificDegree);
  formData.append('currentQuarter', meta.currentQuarter);

  const response = await axiosInstance.post<any>(
    '/degree-plan/sigaa-imports',
    formData,
    {
      headers: {
        'Content-Type': 'multipart/form-data',
      },
    }
  );
  return DegreePlan.fromRaw(response.data);
}

export async function getDegreeSummary(): Promise<AcademicSummary> {
  const response = await axiosInstance.get<any>('/degree-plan/summary');
  return AcademicSummary.fromRaw(response.data?.coefficients ?? response.data);
}

export async function recordCourseStatus(
  courseId: string,
  status: PlannedCourseStatus,
  grade?: CourseGrade
): Promise<DegreePlan> {
  const body: Record<string, any> = { status };
  if (grade) {
    body.grade = grade;
  }
  const response = await axiosInstance.put<any>(
    `/degree-plan/courses/${courseId}/status`,
    body
  );
  return DegreePlan.fromRaw(response.data?.plan ?? response.data);
}

export async function listAdjustmentHistory(): Promise<AdjustmentHistory[]> {
  const response = await axiosInstance.get<any>('/degree-plan/history');
  const list = Array.isArray(response.data) ? response.data : [];
  return list.map((item: any) => AdjustmentHistory.fromRaw(item));
}

export async function undoLastAdjustment(): Promise<DegreePlan> {
  const history = await listAdjustmentHistory();
  const latestReallocation = history.find(
    (entry) => entry.actionType.toUpperCase() === 'REALLOCATION'
  );
  if (!latestReallocation) {
    const plan = await getDegreePlan();
    if (!plan) {
      throw new Error('Nenhum plano encontrado.');
    }
    return plan;
  }
  const response = await axiosInstance.post<any>(
    `/degree-plan/history/${latestReallocation.id}/reversions`
  );
  return DegreePlan.fromRaw(response.data?.plan ?? response.data);
}
