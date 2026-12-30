import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import {
  notebookGateway,
  type SaveNotebookPageInput,
} from '@modules/study-notebook/gateways/notebookGateway';

export function notebookPagesQueryKey(courseCode?: string) {
  return ['notebook-pages', courseCode ?? 'ALL'] as const;
}

export function useNotebookPages(courseCode?: string) {
  return useQuery({
    queryKey: notebookPagesQueryKey(courseCode),
    queryFn: () => notebookGateway.listNotebookPages(courseCode),
  });
}

export function useCreateNotebookPage() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (payload: SaveNotebookPageInput) =>
      notebookGateway.createNotebookPage(payload),
    onSuccess: (created) => {
      queryClient.invalidateQueries({ queryKey: ['notebook-pages'] });
      queryClient.invalidateQueries({
        queryKey: notebookPagesQueryKey(created.courseCode),
      });
    },
  });
}

export function useUpdateNotebookPage() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: ({
      id,
      payload,
    }: {
      id: string;
      payload: SaveNotebookPageInput;
    }) => notebookGateway.updateNotebookPage(id, payload),
    onSuccess: (updated) => {
      queryClient.invalidateQueries({ queryKey: ['notebook-pages'] });
      queryClient.invalidateQueries({
        queryKey: notebookPagesQueryKey(updated.courseCode),
      });
    },
  });
}
