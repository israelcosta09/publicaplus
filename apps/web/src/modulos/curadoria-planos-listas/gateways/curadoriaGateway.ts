import { clienteHttp } from '@shared/api/clienteHttp';
import {
  ListaExercicios,
  type ListaExerciciosDTO,
} from '@modulos/curadoria-planos-listas/entidades/ListaExercicios';

export const curadoriaGateway = {
  async listarListas(disciplinaId: string): Promise<ListaExercicios[]> {
    const dtos = await clienteHttp.get<ListaExerciciosDTO[]>(
      `/curadoria/disciplinas/${encodeURIComponent(disciplinaId)}/listas`
    );
    return dtos.map((dto) => new ListaExercicios(dto));
  },
};
