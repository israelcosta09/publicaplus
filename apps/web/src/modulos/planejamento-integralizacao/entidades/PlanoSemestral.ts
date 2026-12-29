export interface PlanoSemestralDTO {
  id: string;
  semestre: string;
  percentualIntegralizado: number;
}

export class PlanoSemestral {
  public readonly id: string;
  public readonly semestre: string;
  public readonly percentualIntegralizado: number;

  constructor(dto: PlanoSemestralDTO) {
    this.id = dto.id;
    this.semestre = dto.semestre;
    this.percentualIntegralizado = dto.percentualIntegralizado;
  }
}
