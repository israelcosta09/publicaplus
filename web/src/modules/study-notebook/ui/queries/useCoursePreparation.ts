import { useQuery } from '@tanstack/react-query';
import { coursePreparationGateway } from '@modules/study-notebook/gateways/coursePreparationGateway';

export function useCoursePreparationStatus(courseCode: string) {
  return useQuery({
    queryKey: ['course-preparation', courseCode],
    queryFn: () => coursePreparationGateway.getStatus(courseCode),
    enabled: Boolean(courseCode),
    refetchInterval: (query) =>
      query.state.data?.status === 'PREPARING' ? 2500 : false,
  });
}
