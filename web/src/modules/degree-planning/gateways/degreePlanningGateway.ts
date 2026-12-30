import { axiosInstance, HttpError } from '@shared/api/httpClient';
import {
  DegreePlan,
  type InterdisciplinaryDegree,
} from '../entities/DegreePlan';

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
    '/degree-plan/import-sigaa',
    formData,
    {
      headers: {
        'Content-Type': 'multipart/form-data',
      },
    }
  );
  return DegreePlan.fromRaw(response.data);
}
