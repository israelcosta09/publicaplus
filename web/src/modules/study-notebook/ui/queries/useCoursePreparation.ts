import { useEffect } from 'react';
import { useQuery, useQueryClient } from '@tanstack/react-query';
import {
  coursePreparationGateway,
  type CoursePreparationStatus,
} from '@modules/study-notebook/gateways/coursePreparationGateway';
import { axiosInstance } from '@shared/api/httpClient';

export function useCoursePreparationStatus(courseCode: string) {
  const queryClient = useQueryClient();

  const query = useQuery({
    queryKey: ['course-preparation', courseCode],
    queryFn: () => coursePreparationGateway.getStatus(courseCode),
    enabled: Boolean(courseCode),
  });

  useEffect(() => {
    if (!courseCode || query.data?.status !== 'PREPARING') {
      return;
    }

    const controller = new AbortController();
    const baseUrl = (axiosInstance.defaults.baseURL ?? '').replace(/\/$/, '');
    const streamUrl = `${baseUrl}/notebook/preparations/${encodeURIComponent(courseCode)}/stream`;
    const authHeader = String(
      axiosInstance.defaults.headers.common['Authorization'] ?? ''
    );

    void (async () => {
      try {
        const res = await fetch(streamUrl, {
          headers: {
            Accept: 'text/event-stream',
            ...(authHeader ? { Authorization: authHeader } : {}),
          },
          signal: controller.signal,
        });

        if (!res.ok || !res.body) return;

        const reader = res.body.getReader();
        const decoder = new TextDecoder();
        let buffer = '';

        while (true) {
          const { done, value } = await reader.read();
          if (done) break;

          buffer += decoder.decode(value, { stream: true });
          const lines = buffer.split('\n');
          buffer = lines.pop() ?? '';

          for (const line of lines) {
            const trimmed = line.trim();
            if (!trimmed.startsWith('data:')) continue;
            const rawJson = trimmed.slice(5).trim();
            if (!rawJson) continue;
            try {
              const parsed = JSON.parse(rawJson) as CoursePreparationStatus;
              queryClient.setQueryData(
                ['course-preparation', courseCode],
                parsed
              );
              if (parsed.status === 'READY' || parsed.status === 'FAILED') {
                controller.abort();
                return;
              }
            } catch {
              // ignore malformed SSE chunk
            }
          }
        }
      } catch {
        // stream aborted or closed
      }
    })();

    return () => controller.abort();
  }, [courseCode, query.data?.status, queryClient]);

  return query;
}
