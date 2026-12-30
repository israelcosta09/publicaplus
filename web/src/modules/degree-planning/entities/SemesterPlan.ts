export class SemesterPlan {
  constructor(
    public readonly id: string,
    public readonly semester: string,
    public readonly completionPercentage: number
  ) {}

  static fromRaw(raw: any): SemesterPlan {
    return new SemesterPlan(
      String(raw?.id ?? ''),
      String(raw?.semester ?? ''),
      Number(raw?.completionPercentage ?? 0)
    );
  }
}
