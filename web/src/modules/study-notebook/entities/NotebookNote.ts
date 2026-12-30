export class NotebookNote {
  public readonly id: string;
  public readonly courseId: string;
  public readonly conceptTitle: string;
  public readonly updatedAt: Date;

  // eslint-disable-next-line @typescript-eslint/no-explicit-any
  constructor(raw: any) {
    this.id = String(raw?.id ?? '');
    this.courseId = String(raw?.courseId ?? '');
    this.conceptTitle = String(raw?.conceptTitle ?? '');
    this.updatedAt = new Date(raw?.updatedAtIso ?? Date.now());
  }
}
