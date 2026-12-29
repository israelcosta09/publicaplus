export interface SessaoFeynmanDTO {
  id: string;
  conceitoTitulo: string;
  transcricao: string;
  pontuacaoClareza?: number;
}

export class SessaoFeynman {
  public readonly id: string;
  public readonly conceitoTitulo: string;
  public readonly transcricao: string;
  public readonly pontuacaoClareza?: number;

  constructor(dto: SessaoFeynmanDTO) {
    this.id = dto.id;
    this.conceitoTitulo = dto.conceitoTitulo;
    this.transcricao = dto.transcricao;
    this.pontuacaoClareza = dto.pontuacaoClareza;
  }
}
