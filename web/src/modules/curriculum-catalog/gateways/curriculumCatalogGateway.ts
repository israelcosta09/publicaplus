import { httpClient } from '@shared/api/httpClient';
import {
  CatalogCourse,
  type CatalogCourseDTO,
  type CourseCategory,
  type OfferedQuarter,
} from '@modules/curriculum-catalog/entities/CatalogCourse';

export interface CatalogCourseFilters {
  search?: string;
  category?: CourseCategory;
  offeredInQuarter?: OfferedQuarter;
}

export async function listCatalogCourses(
  filters?: CatalogCourseFilters
): Promise<CatalogCourse[]> {
  const params: Record<string, unknown> = {};
  if (filters?.search?.trim()) {
    params.search = filters.search.trim();
  }
  if (filters?.category) {
    params.category = filters.category;
  }
  if (filters?.offeredInQuarter) {
    params.offeredInQuarter = filters.offeredInQuarter;
  }

  const dtos = await httpClient.get<CatalogCourseDTO[]>('/catalog/courses', params);
  return dtos.map((dto) => new CatalogCourse(dto));
}

export async function getCatalogCourseByCode(code: string): Promise<CatalogCourse> {
  const dto = await httpClient.get<CatalogCourseDTO>(
    `/catalog/courses/${encodeURIComponent(code)}`
  );
  return new CatalogCourse(dto);
}

export const curriculumCatalogGateway = {
  listCatalogCourses,
  getCatalogCourseByCode,
};
