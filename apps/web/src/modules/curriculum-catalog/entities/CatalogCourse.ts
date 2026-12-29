export interface CatalogCourseDTO {
  id: string;
  code: string;
  name: string;
  workloadHours: number;
}

export class CatalogCourse {
  public readonly id: string;
  public readonly code: string;
  public readonly name: string;
  public readonly workloadHours: number;

  constructor(dto: CatalogCourseDTO) {
    this.id = dto.id;
    this.code = dto.code;
    this.name = dto.name;
    this.workloadHours = dto.workloadHours;
  }
}
