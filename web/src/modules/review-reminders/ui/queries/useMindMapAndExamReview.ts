import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import {
  mindMapGateway,
  type CreateExamReviewSessionInput,
  type CreateMindMapNodeInput,
  type UpdateExamReviewSessionInput,
  type UpdateMindMapNodeInput,
} from '@modules/review-reminders/gateways/mindMapGateway';

export const MIND_MAP_NODES_QUERY_KEY = ['mindmap-nodes'] as const;
export const EXAM_REVIEW_SESSIONS_QUERY_KEY = ['exam-review-sessions'] as const;

export function useMindMapNodes(courseCode?: string) {
  return useQuery({
    queryKey: [...MIND_MAP_NODES_QUERY_KEY, courseCode ?? ''],
    queryFn: () => mindMapGateway.listMindMapNodes(courseCode),
  });
}

export function useCreateMindMapNode() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (payload: CreateMindMapNodeInput) =>
      mindMapGateway.createMindMapNode(payload),
    onSuccess: () => {
      void queryClient.invalidateQueries({ queryKey: MIND_MAP_NODES_QUERY_KEY });
    },
  });
}

export function useUpdateMindMapNode() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: ({
      id,
      payload,
    }: {
      id: string;
      payload: UpdateMindMapNodeInput;
    }) => mindMapGateway.updateMindMapNode(id, payload),
    onSuccess: () => {
      void queryClient.invalidateQueries({ queryKey: MIND_MAP_NODES_QUERY_KEY });
    },
  });
}

export function useDeleteMindMapNode() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (id: string) => mindMapGateway.deleteMindMapNode(id),
    onSuccess: () => {
      void queryClient.invalidateQueries({ queryKey: MIND_MAP_NODES_QUERY_KEY });
    },
  });
}

export function useExamReviewSessions(courseCode?: string) {
  return useQuery({
    queryKey: [...EXAM_REVIEW_SESSIONS_QUERY_KEY, courseCode ?? ''],
    queryFn: () => mindMapGateway.listExamReviewSessions(courseCode),
  });
}

export function useCreateExamReviewSession() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (payload: CreateExamReviewSessionInput) =>
      mindMapGateway.createExamReviewSession(payload),
    onSuccess: () => {
      void queryClient.invalidateQueries({
        queryKey: EXAM_REVIEW_SESSIONS_QUERY_KEY,
      });
    },
  });
}

export function useCompleteExamReviewSession() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: ({
      id,
      payload,
    }: {
      id: string;
      payload?: Partial<UpdateExamReviewSessionInput>;
    }) => mindMapGateway.completeExamReviewSession(id, payload),
    onSuccess: () => {
      void queryClient.invalidateQueries({
        queryKey: EXAM_REVIEW_SESSIONS_QUERY_KEY,
      });
    },
  });
}
