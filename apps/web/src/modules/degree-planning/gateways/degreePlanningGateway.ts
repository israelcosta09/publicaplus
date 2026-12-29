import { httpClient } from '@shared/api/httpClient';
import {
  SemesterPlan,
  type SemesterPlanDTO,
} from '@modules/degree-planning/entities/SemesterPlan';

export const degreePlanningGateway = {
  async getCurrentPlan(): Promise<SemesterPlan> {
    const dto = await httpClient.get<SemesterPlanDTO>('/planning/current');
    return new SemesterPlan(dto);
  },
};
