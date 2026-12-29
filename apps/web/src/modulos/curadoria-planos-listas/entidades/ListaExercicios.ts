export interface ListaExerciciosDTO {
  id: string;
  titulo: string;
  totalQuestoes: number;
}

export class ListaExercicios {
  public readonly id: string;
  public readonly titulo: string;
  public readonly totalQuestoes: number;

  constructor(dto: ListaExerciciosDTO) {
    this.id = dto.id;
    this.titulo = dto.titulo;
    this.totalQuestoes = dto.totalQuestoes;
  }
}
