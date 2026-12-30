export class AcademicSummary {
  constructor(
    public readonly cr: number,
    public readonly ca: number,
    public readonly cp: number,
    public readonly bctCredits: number,
    public readonly bctTarget: number,
    public readonly aeroCredits: number,
    public readonly aeroTarget: number,
    public readonly totalCredits: number,
    public readonly totalTarget: number
  ) {}

  static fromRaw(raw: any): AcademicSummary {
    return new AcademicSummary(
      Number(raw?.cr ?? 0),
      Number(raw?.ca ?? 0),
      Number(raw?.cp ?? 0),
      Number(raw?.bctCredits ?? 0),
      Number(raw?.bctTarget ?? 108),
      Number(raw?.aeroCredits ?? 0),
      Number(raw?.aeroTarget ?? 202),
      Number(raw?.totalCredits ?? 0),
      Number(raw?.totalTarget ?? 310)
    );
  }

  private calculatePercentage(current: number, target: number): number {
    if (target <= 0) return 0;
    return Math.min(100, Math.max(0, Math.round((current / target) * 100)));
  }

  bctPercentage(): number {
    return this.calculatePercentage(this.bctCredits, this.bctTarget);
  }

  aeroPercentage(): number {
    return this.calculatePercentage(this.aeroCredits, this.aeroTarget);
  }

  totalPercentage(): number {
    return this.calculatePercentage(this.totalCredits, this.totalTarget);
  }

  formatCr(): string {
    return this.cr.toFixed(2);
  }

  formatCa(): string {
    return this.ca.toFixed(2);
  }

  formatCp(): string {
    return this.cp.toFixed(3);
  }
}
