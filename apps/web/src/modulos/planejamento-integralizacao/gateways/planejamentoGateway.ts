import { clienteHttp } from '@shared/api/clienteHttp';
import {
  PlanoSemestral,
  type PlanoSemestralDTO,
} from '@modulos/planejamento-integralizacao/entidades/PlanoSemestral';

export const planejamentoGateway = {
  async obterPlanoAtual(): Promise<PlanoSemestral> {
    const dto = await clienteHttp.get<PlanoSemestralDTO>('/planejamento/atual');
    return new PlanoSemestral(dto);
  },
};
