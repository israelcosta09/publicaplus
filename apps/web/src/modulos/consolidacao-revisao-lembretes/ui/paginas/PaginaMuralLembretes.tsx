import { Bell, Plus } from 'lucide-react';
import { Botao } from '@shared/ui/atomos/Botao';
import {
  useConcluirLembrete,
  useLembretes,
} from '@modulos/consolidacao-revisao-lembretes/ui/queries/useLembretes';
import { CardLembrete } from '@modulos/consolidacao-revisao-lembretes/ui/moleculas/CardLembrete';

export function PaginaMuralLembretes() {
  const { data: lembretes = [], isLoading } = useLembretes();
  const concluirMutation = useConcluirLembrete();

  return (
    <section className="space-y-6">
      <header className="flex flex-wrap items-center justify-between gap-4">
        <div className="flex items-center gap-3">
          <div className="flex h-10 w-10 items-center justify-center rounded-xl bg-blue-100 text-caderno-destaque">
            <Bell className="h-5 w-5" aria-hidden="true" />
          </div>
          <div>
            <h1 className="text-2xl font-bold text-caderno-tinta">
              Mural de Lembretes
            </h1>
            <p className="text-sm text-caderno-grafite">
              Provas, entregas de listas e revisões espaçadas do semestre.
            </p>
          </div>
        </div>

        <Botao icone={Plus}>Novo lembrete</Botao>
      </header>

      {isLoading ? (
        <p className="text-sm text-caderno-grafite">Carregando lembretes...</p>
      ) : (
        <div className="grid gap-4 md:grid-cols-2">
          {lembretes.map((lembrete) => (
            <CardLembrete
              key={lembrete.id}
              lembrete={lembrete}
              concluindo={concluirMutation.isPending}
              aoConcluir={(id) => concluirMutation.mutate(id)}
            />
          ))}
        </div>
      )}
    </section>
  );
}
