import { httpClient } from '@shared/api/httpClient';
import {
  CatalogCourse,
  type CatalogCourseDTO,
} from '@modules/curriculum-catalog/entities/CatalogCourse';

export const curriculumCatalogGateway = {
  async listCourses(): Promise<CatalogCourse[]> {
    const dtos = await httpClient.get<CatalogCourseDTO[]>('/catalog/courses');
    return dtos.map((dto) => new CatalogCourse(dto));
  },
};
