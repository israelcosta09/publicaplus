import { PlannedCourse } from './PlannedCourse';

export type InterdisciplinaryDegree = 'BCT' | 'BCH';
export type OnboardingMode = 'MANUAL' | 'SIGAA_PDF';

export class DegreePlan {
  constructor(
    public readonly id: string,
    public readonly studentId: string,
    public readonly interdisciplinaryDegree: InterdisciplinaryDegree,
    public readonly specificDegree: string,
    public readonly currentQuarter: string,
    public readonly onboardingMode: OnboardingMode,
    public readonly courses: PlannedCourse[]
  ) {}

  static fromRaw(raw: any): DegreePlan {
    const rawCourses = Array.isArray(raw?.courses) ? raw.courses : [];
    return new DegreePlan(
      String(raw?.id ?? ''),
      String(raw?.studentId ?? ''),
      (raw?.interdisciplinaryDegree as InterdisciplinaryDegree) ?? 'BCT',
      String(raw?.specificDegree ?? ''),
      String(raw?.currentQuarter ?? ''),
      (raw?.onboardingMode as OnboardingMode) ?? 'MANUAL',
      rawCourses.map((course: any) => PlannedCourse.fromRaw(course))
    );
  }

  currentQuarterCourses(): PlannedCourse[] {
    return this.courses.filter(
      (course) =>
        course.quarter === this.currentQuarter && course.status === 'PLANNED'
    );
  }

  completedCourses(): PlannedCourse[] {
    return this.courses.filter((course) => course.status === 'COMPLETED');
  }

  isEmptyCurrentQuarter(): boolean {
    return this.currentQuarterCourses().length === 0;
  }

  getInterdisciplinaryLabel(): string {
    return this.interdisciplinaryDegree === 'BCH' ? 'BC&H' : 'BC&T';
  }
}
