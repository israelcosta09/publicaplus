export interface ExerciseListDTO {
  id: string;
  title: string;
  totalQuestions: number;
}

export class ExerciseList {
  public readonly id: string;
  public readonly title: string;
  public readonly totalQuestions: number;

  constructor(dto: ExerciseListDTO) {
    this.id = dto.id;
    this.title = dto.title;
    this.totalQuestions = dto.totalQuestions;
  }
}
