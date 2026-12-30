import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import {
  createManualDegreePlan,
  getDegreePlan,
  importSigaaPdf,
  type DegreePlanMetaPayload,
} from '../../gateways/degreePlanningGateway';

export const DEGREE_PLAN_QUERY_KEY = ['degree-plan'] as const;

export function useDegreePlan() {
  return useQuery({
    queryKey: DEGREE_PLAN_QUERY_KEY,
    queryFn: getDegreePlan,
  });
}

export function useCreateManualDegreePlan() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (payload: DegreePlanMetaPayload) =>
      createManualDegreePlan(payload),
    onSuccess: (plan) => {
      queryClient.setQueryData(DEGREE_PLAN_QUERY_KEY, plan);
      void queryClient.invalidateQueries({ queryKey: DEGREE_PLAN_QUERY_KEY });
    },
  });
}

export function useImportSigaaPdf() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: ({
      file,
      meta,
    }: {
      file: File;
      meta: DegreePlanMetaPayload;
    }) => importSigaaPdf(file, meta),
    onSuccess: (plan) => {
      queryClient.setQueryData(DEGREE_PLAN_QUERY_KEY, plan);
      void queryClient.invalidateQueries({ queryKey: DEGREE_PLAN_QUERY_KEY });
    },
  });
}
