import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import type { CuratedCourse } from '@modules/course-curation/entities/CuratedCourse';
import { courseCurationGateway } from '@modules/course-curation/gateways/courseCurationGateway';

export const CURATED_COURSES_QUERY_KEY = ['curation', 'courses'] as const;

export function useCuratedCourses() {
  return useQuery({
    queryKey: CURATED_COURSES_QUERY_KEY,
    queryFn: () => courseCurationGateway.listCuratedCourses(),
  });
}

export function useSuggestConcepts() {
  return useMutation({
    mutationFn: ({
      courseCode,
      courseName,
      syllabusText,
      syllabusFile,
      syllabusFiles,
    }: {
      courseCode: string;
      courseName: string;
      syllabusText?: string;
      syllabusFile?: File | null;
      syllabusFiles?: File[];
    }) =>
      courseCurationGateway.suggestConcepts(
        courseCode,
        courseName,
        syllabusText,
        syllabusFile,
        syllabusFiles
      ),
  });
}

export function useCreateCuratedCourse() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (
      course: Pick<
        CuratedCourse,
        'courseCode' | 'courseName' | 'quarter' | 'syllabusSource' | 'concepts'
      >
    ) => courseCurationGateway.createCuratedCourse(course),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: CURATED_COURSES_QUERY_KEY });
    },
  });
}

export function useDeleteCuratedCourse() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (id: string) => courseCurationGateway.deleteCuratedCourse(id),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: CURATED_COURSES_QUERY_KEY });
    },
  });
}
