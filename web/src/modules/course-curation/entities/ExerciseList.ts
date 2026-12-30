export class ExerciseList {
  public readonly id: string;
  public readonly title: string;
  public readonly totalQuestions: number;

  // eslint-disable-next-line @typescript-eslint/no-explicit-any
  constructor(raw: any) {
    this.id = String(raw?.id ?? '');
    this.title = String(raw?.title ?? '');
    this.totalQuestions = Number(raw?.totalQuestions ?? 0);
  }
}
