import type { ReactNode } from 'react';
import {
  AlertTriangle,
  CalendarClock,
  CheckCircle2,
  ClipboardList,
  RefreshCw,
} from 'lucide-react';
import { Badge } from '@shared/ui/atomos/Badge';

export type TipoLembrete = 'PROVA' | 'ENTREGA_LISTA' | 'REVISAO_ESPACADA';
export type StatusLembrete = 'PENDENTE' | 'CONCLUIDO' | 'ATRASADO';

export interface LembreteDTO {
  id: string;
  titulo: string;
  disciplinaNome: string;
  tipo: TipoLembrete;
  status: StatusLembrete;
  dataAlvoIso: string;
  observacao?: string;
}

/**
 * Entidade rica de domínio no Frontend:
 * concentra regras de exibição e comportamento (retornando TSX quando pertinente).
 */
export class Lembrete {
  public readonly id: string;
  public readonly titulo: string;
  public readonly disciplinaNome: string;
  public readonly tipo: TipoLembrete;
  public readonly status: StatusLembrete;
  public readonly dataAlvo: Date;
  public readonly observacao?: string;

  constructor(dto: LembreteDTO) {
    this.id = dto.id;
    this.titulo = dto.titulo;
    this.disciplinaNome = dto.disciplinaNome;
    this.tipo = dto.tipo;
    this.status = dto.status;
    this.dataAlvo = new Date(dto.dataAlvoIso);
    this.observacao = dto.observacao;
  }

  diasRestantes(referencia: Date = new Date()): number {
    const inicioHoje = new Date(
      referencia.getFullYear(),
      referencia.getMonth(),
      referencia.getDate()
    );
    const inicioAlvo = new Date(
      this.dataAlvo.getFullYear(),
      this.dataAlvo.getMonth(),
      this.dataAlvo.getDate()
    );
    const diffMs = inicioAlvo.getTime() - inicioHoje.getTime();
    return Math.round(diffMs / (1000 * 60 * 60 * 24));
  }

  rotuloPrazo(): string {
    const dias = this.diasRestantes();
    if (this.status === 'CONCLUIDO') return 'Concluído';
    if (dias < 0) return `Atrasado há ${Math.abs(dias)} dia(s)`;
    if (dias === 0) return 'Para hoje';
    if (dias === 1) return 'Para amanhã';
    return `Em ${dias} dias`;
  }

  renderizarBadgeTipo(): ReactNode {
    switch (this.tipo) {
      case 'PROVA':
        return (
          <Badge variante="vermelho" icone={AlertTriangle}>
            Prova
          </Badge>
        );
      case 'ENTREGA_LISTA':
        return (
          <Badge variante="azul" icone={ClipboardList}>
            Entrega de Lista
          </Badge>
        );
      case 'REVISAO_ESPACADA':
        return (
          <Badge variante="roxo" icone={RefreshCw}>
            Revisão Espaçada
          </Badge>
        );
    }
  }

  renderizarBadgeStatus(): ReactNode {
    if (this.status === 'CONCLUIDO') {
      return (
        <Badge variante="verde" icone={CheckCircle2}>
          Concluído
        </Badge>
      );
    }
    const atrasado = this.status === 'ATRASADO' || this.diasRestantes() < 0;
    return (
      <Badge variante={atrasado ? 'vermelho' : 'amarelo'} icone={CalendarClock}>
        {this.rotuloPrazo()}
      </Badge>
    );
  }
}
