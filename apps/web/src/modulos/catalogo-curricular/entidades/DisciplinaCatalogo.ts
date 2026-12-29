export interface DisciplinaCatalogoDTO {
  id: string;
  codigo: string;
  nome: string;
  cargaHoraria: number;
}

export class DisciplinaCatalogo {
  public readonly id: string;
  public readonly codigo: string;
  public readonly nome: string;
  public readonly cargaHoraria: number;

  constructor(dto: DisciplinaCatalogoDTO) {
    this.id = dto.id;
    this.codigo = dto.codigo;
    this.nome = dto.nome;
    this.cargaHoraria = dto.cargaHoraria;
  }
}
