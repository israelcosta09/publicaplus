import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import {
  videoIndexingGateway,
  type CreateIndexedVideoInput,
} from '@modules/study-notebook/gateways/videoIndexingGateway';

export function indexedVideosQueryKey(courseCode?: string, concept?: string) {
  return ['indexed-videos', courseCode ?? 'ALL', concept ?? 'ALL'] as const;
}

export function useIndexedVideos(courseCode?: string, concept?: string) {
  return useQuery({
    queryKey: indexedVideosQueryKey(courseCode, concept),
    queryFn: () => videoIndexingGateway.listIndexedVideos(courseCode, concept),
  });
}

export function useCreateIndexedVideo() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (payload: CreateIndexedVideoInput) =>
      videoIndexingGateway.createIndexedVideo(payload),
    onSuccess: (created) => {
      queryClient.invalidateQueries({ queryKey: ['indexed-videos'] });
      queryClient.invalidateQueries({
        queryKey: indexedVideosQueryKey(
          created.courseCode,
          created.conceptTitle
        ),
      });
    },
  });
}

export function useDeleteIndexedVideo() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (id: string) => videoIndexingGateway.deleteIndexedVideo(id),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['indexed-videos'] });
    },
  });
}
