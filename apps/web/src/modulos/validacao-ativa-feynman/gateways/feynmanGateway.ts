import { clienteHttp } from '@shared/api/clienteHttp';
import {
  SessaoFeynman,
  type SessaoFeynmanDTO,
} from '@modulos/validacao-ativa-feynman/entidades/SessaoFeynman';

export const feynmanGateway = {
  async submeterExplicacao(
    conceitoTitulo: string,
    transcricao: string
  ): Promise<SessaoFeynman> {
    const dto = await clienteHttp.post<SessaoFeynmanDTO, Record<string, unknown>>(
      '/feynman/sessoes',
      { conceitoTitulo, transcricao }
    );
    return new SessaoFeynman(dto);
  },
};
