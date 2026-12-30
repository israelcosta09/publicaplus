import { useQuery } from '@tanstack/react-query';
import {
  curriculumCatalogGateway,
  type CatalogCourseFilters,
} from '@modules/curriculum-catalog/gateways/curriculumCatalogGateway';

export const CATALOG_COURSES_QUERY_KEY = ['catalog-courses'] as const;

export function useCatalogCourses(filters?: CatalogCourseFilters) {
  return useQuery({
    queryKey: [...CATALOG_COURSES_QUERY_KEY, filters ?? {}],
    queryFn: () => curriculumCatalogGateway.listCatalogCourses(filters),
  });
}

export function useCatalogCourse(code: string) {
  return useQuery({
    queryKey: [...CATALOG_COURSES_QUERY_KEY, code],
    queryFn: () => curriculumCatalogGateway.getCatalogCourseByCode(code),
    enabled: Boolean(code),
  });
}
