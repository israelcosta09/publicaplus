export interface SemesterPlanDTO {
  id: string;
  semester: string;
  completionPercentage: number;
}

export class SemesterPlan {
  public readonly id: string;
  public readonly semester: string;
  public readonly completionPercentage: number;

  constructor(dto: SemesterPlanDTO) {
    this.id = dto.id;
    this.semester = dto.semester;
    this.completionPercentage = dto.completionPercentage;
  }
}
