import { axiosInstance, httpClient } from '@shared/api/httpClient';
import { CuratedCourse } from '@modules/course-curation/entities/CuratedCourse';
import { ExerciseList } from '@modules/course-curation/entities/ExerciseList';

export const courseCurationGateway = {
  async listExerciseLists(courseId: string): Promise<ExerciseList[]> {
    // eslint-disable-next-line @typescript-eslint/no-explicit-any
    const rawList = await httpClient.get<any[]>(
      `/course-curation/courses/${encodeURIComponent(courseId)}/exercise-lists`
    );
    return rawList.map((item) => new ExerciseList(item));
  },

  async listCuratedCourses(): Promise<CuratedCourse[]> {
    // eslint-disable-next-line @typescript-eslint/no-explicit-any
    const rawList = await httpClient.get<any[]>('/course-curation/courses');
    return rawList.map((item) => new CuratedCourse(item));
  },

  async suggestConcepts(
    courseCode: string,
    courseName: string,
    syllabusText?: string,
    syllabusFile?: File | null,
    syllabusFiles?: File[]
  ): Promise<string[]> {
    const fullCourseName = `${courseCode} - ${courseName}`;
    const pdfFiles = (syllabusFiles && syllabusFiles.length > 0
      ? syllabusFiles
      : syllabusFile
        ? [syllabusFile]
        : []
    ).filter((f) => f.name.toLowerCase().endsWith('.pdf'));

    if (pdfFiles.length > 0) {
      const formData = new FormData();
      for (const pdf of pdfFiles) {
        formData.append('files', pdf);
      }
      formData.append('courseName', fullCourseName);
      // eslint-disable-next-line @typescript-eslint/no-explicit-any
      const response = await axiosInstance.post<any>(
        '/course-curation/pdf-extractions',
        formData,
        { headers: { 'Content-Type': 'multipart/form-data' } }
      );
      const concepts = Array.isArray(response.data?.concepts)
        ? response.data.concepts
        : [];
      // eslint-disable-next-line @typescript-eslint/no-explicit-any
      return concepts.map((c: any) => (typeof c === 'string' ? c : String(c?.title ?? ''))).filter(Boolean);
    }

    const body = syllabusText?.trim()
      ? { courseName: fullCourseName, syllabusText: syllabusText.trim() }
      : { courseName: fullCourseName };
    // eslint-disable-next-line @typescript-eslint/no-explicit-any
    const result = await httpClient.post<any, any>(
      '/course-curation/concept-extractions',
      body
    );
    if (Array.isArray(result)) {
      return result;
    }
    const concepts = Array.isArray(result?.concepts) ? result.concepts : [];
    // eslint-disable-next-line @typescript-eslint/no-explicit-any
    return concepts.map((c: any) => (typeof c === 'string' ? c : String(c?.title ?? ''))).filter(Boolean);
  },

  async createCuratedCourse(
    course: Pick<
      CuratedCourse,
      'courseCode' | 'courseName' | 'quarter' | 'syllabusSource' | 'concepts'
    >
  ): Promise<CuratedCourse> {
    // eslint-disable-next-line @typescript-eslint/no-explicit-any
    const raw = await httpClient.post<any, any>(
      '/course-curation/courses',
      course
    );
    return new CuratedCourse(raw);
  },

  async deleteCuratedCourse(id: string): Promise<void> {
    await httpClient.delete<void>('/course-curation/courses', id);
  },
};
