import { clienteHttp } from '@shared/api/clienteHttp';
import {
  AnotacaoCaderno,
  type AnotacaoCadernoDTO,
} from '@modulos/estudo-caderno-diagnostico/entidades/AnotacaoCaderno';

export const cadernoGateway = {
  async listarAnotacoes(disciplinaId: string): Promise<AnotacaoCaderno[]> {
    const dtos = await clienteHttp.get<AnotacaoCadernoDTO[]>(
      `/caderno/disciplinas/${encodeURIComponent(disciplinaId)}/anotacoes`
    );
    return dtos.map((dto) => new AnotacaoCaderno(dto));
  },
};
