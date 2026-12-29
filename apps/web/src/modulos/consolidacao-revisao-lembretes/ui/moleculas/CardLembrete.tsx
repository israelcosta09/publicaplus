import { BookOpen, Check } from 'lucide-react';
import { Botao } from '@shared/ui/atomos/Botao';
import type { Lembrete } from '@modulos/consolidacao-revisao-lembretes/entidades/Lembrete';

export interface CardLembreteProps {
  lembrete: Lembrete;
  aoConcluir?: (id: string) => void;
  concluindo?: boolean;
}

export function CardLembrete({
  lembrete,
  aoConcluir,
  concluindo = false,
}: CardLembreteProps) {
  return (
    <article className="rounded-xl border border-caderno-pauta bg-white/85 p-4 shadow-sm backdrop-blur-[1px] transition-shadow hover:shadow-md">
      <div className="flex flex-wrap items-start justify-between gap-2">
        <div className="flex flex-wrap items-center gap-2">
          {lembrete.renderizarBadgeTipo()}
          {lembrete.renderizarBadgeStatus()}
        </div>

        <span className="inline-flex items-center gap-1 text-xs font-medium text-caderno-grafite">
          <BookOpen className="h-3.5 w-3.5" aria-hidden="true" />
          {lembrete.disciplinaNome}
        </span>
      </div>

      <h3 className="mt-3 text-base font-semibold text-caderno-tinta">
        {lembrete.titulo}
      </h3>

      {lembrete.observacao && (
        <p className="mt-1 text-sm text-caderno-grafite">{lembrete.observacao}</p>
      )}

      {lembrete.status !== 'CONCLUIDO' && aoConcluir && (
        <div className="mt-4 flex justify-end">
          <Botao
            variante="secundario"
            tamanho="sm"
            icone={Check}
            disabled={concluindo}
            onClick={() => aoConcluir(lembrete.id)}
          >
            Marcar como concluído
          </Botao>
        </div>
      )}
    </article>
  );
}
