import type { ReactNode } from 'react';
import { BookOpen, CheckCircle2, XCircle, Ban } from 'lucide-react';

export type PlannedCourseStatus = 'PLANNED' | 'COMPLETED' | 'FAILED' | 'CANCELLED';

export interface CourseCredits {
  theory: number;
  practice: number;
  extension: number;
  individual: number;
  cpCredits: number;
}

export class PlannedCourse {
  constructor(
    public readonly id: string,
    public readonly courseCode: string,
    public readonly courseName: string,
    public readonly quarter: string,
    public readonly status: PlannedCourseStatus,
    public readonly grade: string | null,
    public readonly credits: CourseCredits
  ) {}

  static fromRaw(raw: any): PlannedCourse {
    const rawCredits = raw?.credits ?? {};
    return new PlannedCourse(
      String(raw?.id ?? ''),
      String(raw?.courseCode ?? ''),
      String(raw?.courseName ?? ''),
      String(raw?.quarter ?? ''),
      (raw?.status as PlannedCourseStatus) ?? 'PLANNED',
      raw?.grade != null ? String(raw.grade) : null,
      {
        theory: Number(rawCredits.theory ?? 0),
        practice: Number(rawCredits.practice ?? 0),
        extension: Number(rawCredits.extension ?? 0),
        individual: Number(rawCredits.individual ?? 0),
        cpCredits: Number(rawCredits.cpCredits ?? 0),
      }
    );
  }

  renderStatusBadge(): ReactNode {
    switch (this.status) {
      case 'COMPLETED':
        return (
          <span className="inline-flex items-center gap-1 rounded-full border border-emerald-300 bg-emerald-50 px-2.5 py-0.5 text-xs font-semibold text-emerald-800">
            <CheckCircle2 className="h-3.5 w-3.5" aria-hidden="true" />
            Aprovada{this.grade ? ` (${this.grade})` : ''}
          </span>
        );
      case 'FAILED':
        return (
          <span className="inline-flex items-center gap-1 rounded-full border border-red-300 bg-red-50 px-2.5 py-0.5 text-xs font-semibold text-red-800">
            <XCircle className="h-3.5 w-3.5" aria-hidden="true" />
            Reprovada{this.grade ? ` (${this.grade})` : ''}
          </span>
        );
      case 'CANCELLED':
        return (
          <span className="inline-flex items-center gap-1 rounded-full border border-stone-300 bg-stone-100 px-2.5 py-0.5 text-xs font-semibold text-stone-700">
            <Ban className="h-3.5 w-3.5" aria-hidden="true" />
            Cancelada
          </span>
        );
      case 'PLANNED':
      default:
        return (
          <span className="inline-flex items-center gap-1 rounded-full border border-sky-300 bg-sky-50 px-2.5 py-0.5 text-xs font-semibold text-sky-800">
            <BookOpen className="h-3.5 w-3.5" aria-hidden="true" />
            Em andamento
          </span>
        );
    }
  }
}
