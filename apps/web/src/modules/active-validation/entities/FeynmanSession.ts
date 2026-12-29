export interface FeynmanSessionDTO {
  id: string;
  conceptTitle: string;
  transcript: string;
  clarityScore?: number;
}

export class FeynmanSession {
  public readonly id: string;
  public readonly conceptTitle: string;
  public readonly transcript: string;
  public readonly clarityScore?: number;

  constructor(dto: FeynmanSessionDTO) {
    this.id = dto.id;
    this.conceptTitle = dto.conceptTitle;
    this.transcript = dto.transcript;
    this.clarityScore = dto.clarityScore;
  }
}
