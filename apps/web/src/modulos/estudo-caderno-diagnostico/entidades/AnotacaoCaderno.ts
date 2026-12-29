export interface AnotacaoCadernoDTO {
  id: string;
  disciplinaId: string;
  conceitoTitulo: string;
  atualizadoEmIso: string;
}

export class AnotacaoCaderno {
  public readonly id: string;
  public readonly disciplinaId: string;
  public readonly conceitoTitulo: string;
  public readonly atualizadoEm: Date;

  constructor(dto: AnotacaoCadernoDTO) {
    this.id = dto.id;
    this.disciplinaId = dto.disciplinaId;
    this.conceitoTitulo = dto.conceitoTitulo;
    this.atualizadoEm = new Date(dto.atualizadoEmIso);
  }
}
