import { clienteHttp } from '@shared/api/clienteHttp';
import {
  Lembrete,
  type LembreteDTO,
  type TipoLembrete,
} from '@modulos/consolidacao-revisao-lembretes/entidades/Lembrete';

export interface CriarLembreteInput {
  titulo: string;
  disciplinaNome: string;
  tipo: TipoLembrete;
  dataAlvoIso: string;
  observacao?: string;
}

const DADOS_EXEMPLO_FALLBACK: LembreteDTO[] = [
  {
    id: 'lemb-1',
    titulo: 'P1 de Cálculo Diferencial e Integral I',
    disciplinaNome: 'Cálculo I',
    tipo: 'PROVA',
    status: 'PENDENTE',
    dataAlvoIso: new Date(Date.now() + 3 * 24 * 60 * 60 * 1000).toISOString(),
    observacao: 'Revisar Limites Fundamentais e Regra da Cadeia.',
  },
  {
    id: 'lemb-2',
    titulo: 'Lista 02 — Estruturas de Dados Lineares',
    disciplinaNome: 'Estruturas de Dados',
    tipo: 'ENTREGA_LISTA',
    status: 'PENDENTE',
    dataAlvoIso: new Date(Date.now() + 1 * 24 * 60 * 60 * 1000).toISOString(),
    observacao: 'Exercícios 4 a 9 marcados como pendência no OCR.',
  },
  {
    id: 'lemb-3',
    titulo: 'Revisão Feynman — Teorema de Gauss',
    disciplinaNome: 'Física III',
    tipo: 'REVISAO_ESPACADA',
    status: 'CONCLUIDO',
    dataAlvoIso: new Date(Date.now() - 1 * 24 * 60 * 60 * 1000).toISOString(),
  },
];

export const lembreteGateway = {
  async listar(): Promise<Lembrete[]> {
    try {
      const dtos = await clienteHttp.get<LembreteDTO[]>('/lembretes');
      return dtos.map((dto) => new Lembrete(dto));
    } catch {
      // Fallback local enquanto a API não estiver rodando
      return DADOS_EXEMPLO_FALLBACK.map((dto) => new Lembrete(dto));
    }
  },

  async criar(dados: CriarLembreteInput): Promise<Lembrete> {
    const dto = await clienteHttp.post<LembreteDTO, Record<string, unknown>>(
      '/lembretes',
      {
        titulo: dados.titulo,
        disciplinaNome: dados.disciplinaNome,
        tipo: dados.tipo,
        dataAlvoIso: dados.dataAlvoIso,
        observacao: dados.observacao,
      }
    );
    return new Lembrete(dto);
  },

  async concluir(id: string): Promise<Lembrete> {
    const dto = await clienteHttp.put<LembreteDTO, Record<string, unknown>>(
      '/lembretes',
      id,
      { status: 'CONCLUIDO' }
    );
    return new Lembrete(dto);
  },
};
