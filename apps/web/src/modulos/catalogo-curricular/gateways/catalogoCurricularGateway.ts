import { clienteHttp } from '@shared/api/clienteHttp';
import {
  DisciplinaCatalogo,
  type DisciplinaCatalogoDTO,
} from '@modulos/catalogo-curricular/entidades/DisciplinaCatalogo';

export const catalogoCurricularGateway = {
  async listarDisciplinas(): Promise<DisciplinaCatalogo[]> {
    const dtos = await clienteHttp.get<DisciplinaCatalogoDTO[]>('/catalogo/disciplinas');
    return dtos.map((dto) => new DisciplinaCatalogo(dto));
  },
};
