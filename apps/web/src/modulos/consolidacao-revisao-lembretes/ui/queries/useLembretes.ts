import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import {
  lembreteGateway,
  type CriarLembreteInput,
} from '@modulos/consolidacao-revisao-lembretes/gateways/lembreteGateway';

export const CHAVE_LEMBRETES = ['lembretes'] as const;

export function useLembretes() {
  return useQuery({
    queryKey: CHAVE_LEMBRETES,
    queryFn: () => lembreteGateway.listar(),
  });
}

export function useCriarLembrete() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (dados: CriarLembreteInput) => lembreteGateway.criar(dados),
    onSuccess: () => {
      void queryClient.invalidateQueries({ queryKey: CHAVE_LEMBRETES });
    },
  });
}

export function useConcluirLembrete() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (id: string) => lembreteGateway.concluir(id),
    onSuccess: () => {
      void queryClient.invalidateQueries({ queryKey: CHAVE_LEMBRETES });
    },
  });
}
