import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { guidedExerciseGateway } from '@modules/study-notebook/gateways/guidedExerciseGateway';

export function guidedExercisesQueryKey(courseCode: string, concept?: string) {
  return ['guided-exercises', courseCode, concept ?? 'ALL'] as const;
}

export function useGuidedExercises(courseCode: string, concept?: string) {
  return useQuery({
    queryKey: guidedExercisesQueryKey(courseCode, concept),
    queryFn: () => guidedExerciseGateway.listExercises(courseCode, concept),
    enabled: Boolean(courseCode),
  });
}

export function useCreateGuidedExercise() {
  const queryClient = useQueryClient();

  return useMutation({
    // eslint-disable-next-line @typescript-eslint/no-explicit-any
    mutationFn: (payload: any) => guidedExerciseGateway.createExercise(payload),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['guided-exercises'] });
    },
  });
}

export function useDiagnoseGuidedExercise() {
  const queryClient = useQueryClient();

  return useMutation({
    // eslint-disable-next-line @typescript-eslint/no-explicit-any
    mutationFn: ({ id, payload }: { id: string; payload: any }) =>
      guidedExerciseGateway.diagnoseExercise(id, payload),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['guided-exercises'] });
    },
  });
}

export function useDeleteGuidedExercise() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (id: string) => guidedExerciseGateway.deleteExercise(id),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['guided-exercises'] });
    },
  });
}

export function useImportExercisesPdf() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: ({
      file,
      courseCode,
      concept,
    }: {
      file: File;
      courseCode: string;
      concept: string;
    }) => guidedExerciseGateway.importExercisesPdf(file, courseCode, concept),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['guided-exercises'] });
    },
  });
}
