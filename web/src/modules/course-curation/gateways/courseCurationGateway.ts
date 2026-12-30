import { httpClient } from '@shared/api/httpClient';
import {
  ExerciseList,
  type ExerciseListDTO,
} from '@modules/course-curation/entities/ExerciseList';

export const courseCurationGateway = {
  async listExerciseLists(courseId: string): Promise<ExerciseList[]> {
    const dtos = await httpClient.get<ExerciseListDTO[]>(
      `/curation/courses/${encodeURIComponent(courseId)}/exercise-lists`
    );
    return dtos.map((dto) => new ExerciseList(dto));
  },
};
