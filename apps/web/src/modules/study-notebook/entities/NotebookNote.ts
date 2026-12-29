export interface NotebookNoteDTO {
  id: string;
  courseId: string;
  conceptTitle: string;
  updatedAtIso: string;
}

export class NotebookNote {
  public readonly id: string;
  public readonly courseId: string;
  public readonly conceptTitle: string;
  public readonly updatedAt: Date;

  constructor(dto: NotebookNoteDTO) {
    this.id = dto.id;
    this.courseId = dto.courseId;
    this.conceptTitle = dto.conceptTitle;
    this.updatedAt = new Date(dto.updatedAtIso);
  }
}
