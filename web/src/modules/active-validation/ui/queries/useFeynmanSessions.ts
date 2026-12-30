import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { feynmanGateway } from '@modules/active-validation/gateways/feynmanGateway';

export function feynmanSessionsQueryKey(courseCode?: string) {
  return ['feynman-sessions', courseCode ?? 'ALL'] as const;
}

export function useFeynmanSessions(courseCode?: string) {
  return useQuery({
    queryKey: feynmanSessionsQueryKey(courseCode),
    queryFn: () => feynmanGateway.listSessions(courseCode),
  });
}

export function useCreateFeynmanSession() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: ({
      courseCode,
      conceptTitle,
      studentExplanation,
    }: {
      courseCode: string;
      conceptTitle: string;
      studentExplanation: string;
    }) => feynmanGateway.createSession(courseCode, conceptTitle, studentExplanation),
    onSuccess: (created) => {
      queryClient.invalidateQueries({ queryKey: ['feynman-sessions'] });
      queryClient.invalidateQueries({
        queryKey: feynmanSessionsQueryKey(created.courseCode),
      });
    },
  });
}

export function useEvaluateFeynmanSession() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: ({
      id,
      studentExplanation,
      withConsultation = false,
    }: {
      id: string;
      studentExplanation: string;
      withConsultation?: boolean;
    }) =>
      feynmanGateway.evaluateSession(id, studentExplanation, withConsultation),
    onSuccess: (evaluated) => {
      queryClient.invalidateQueries({ queryKey: ['feynman-sessions'] });
      queryClient.invalidateQueries({
        queryKey: feynmanSessionsQueryKey(evaluated.courseCode),
      });
    },
  });
}

export function useDeleteFeynmanSession() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (id: string) => feynmanGateway.deleteSession(id),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['feynman-sessions'] });
    },
  });
}
