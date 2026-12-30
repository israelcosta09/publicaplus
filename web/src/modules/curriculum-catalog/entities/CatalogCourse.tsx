import type { ReactNode } from 'react';
import {
  BookMarked,
  Calendar,
  Compass,
  Cpu,
  GraduationCap,
  Layers,
  Sparkles,
} from 'lucide-react';
import { Badge, type BadgeVariant } from '@shared/ui/atoms/Badge';

export type CourseCategory =
  | 'MANDATORY_BCT'
  | 'MANDATORY_AERO'
  | 'COMMON_ENGINEERING'
  | 'LIMITED_OPTION'
  | 'FREE_OPTION'
  | 'INTEGRATING_COMPONENT';

export type OfferedQuarter = 1 | 2 | 3;

export interface CatalogCourseCreditsDTO {
  theory: number;
  practice: number;
  extension: number;
  individual: number;
  cpCredits: number;
}

export interface CatalogCourseDTO {
  id: string;
  code: string;
  name: string;
  category: CourseCategory;
  credits: CatalogCourseCreditsDTO;
  offeredQ1: boolean;
  offeredQ2: boolean;
  offeredQ3: boolean;
  reallocationPriority: number;
  courseClassifications: string;
  syllabus: string;
}

export const COURSE_CATEGORY_LABELS: Record<CourseCategory, string> = {
  MANDATORY_BCT: 'Obrigatória BC&T',
  MANDATORY_AERO: 'Obrigatória Aero',
  COMMON_ENGINEERING: 'Comuns Eng.',
  LIMITED_OPTION: 'Opção Limitada',
  FREE_OPTION: 'Opção Livre',
  INTEGRATING_COMPONENT: 'Integralizador',
};

const CATEGORY_BADGE_CONFIG: Record<
  CourseCategory,
  { variant: BadgeVariant; icon: typeof GraduationCap }
> = {
  MANDATORY_BCT: { variant: 'blue', icon: GraduationCap },
  MANDATORY_AERO: { variant: 'red', icon: Compass },
  COMMON_ENGINEERING: { variant: 'purple', icon: Cpu },
  LIMITED_OPTION: { variant: 'yellow', icon: Layers },
  FREE_OPTION: { variant: 'green', icon: Sparkles },
  INTEGRATING_COMPONENT: { variant: 'neutral', icon: BookMarked },
};

/**
 * Rich frontend domain entity for a UFABC catalog course.
 */
export class CatalogCourse {
  public readonly id: string;
  public readonly code: string;
  public readonly name: string;
  public readonly category: CourseCategory;
  public readonly credits: CatalogCourseCreditsDTO;
  public readonly offeredQ1: boolean;
  public readonly offeredQ2: boolean;
  public readonly offeredQ3: boolean;
  public readonly reallocationPriority: number;
  public readonly courseClassifications: string;
  public readonly syllabus: string;

  constructor(dto: CatalogCourseDTO) {
    this.id = dto.id;
    this.code = dto.code;
    this.name = dto.name;
    this.category = dto.category;
    this.credits = dto.credits;
    this.offeredQ1 = dto.offeredQ1;
    this.offeredQ2 = dto.offeredQ2;
    this.offeredQ3 = dto.offeredQ3;
    this.reallocationPriority = dto.reallocationPriority;
    this.courseClassifications = dto.courseClassifications;
    this.syllabus = dto.syllabus;
  }

  tpeiLabel(): string {
    const { theory, practice, extension, individual } = this.credits;
    return `${theory}-${practice}-${extension}-${individual}`;
  }

  cpCredits(): number {
    return this.credits.cpCredits;
  }

  renderCategoryBadge(): ReactNode {
    const config = CATEGORY_BADGE_CONFIG[this.category];
    return (
      <Badge variant={config.variant} icon={config.icon}>
        {COURSE_CATEGORY_LABELS[this.category]}
      </Badge>
    );
  }

  renderOfferBadges(): ReactNode {
    const quarters: Array<{ offered: boolean; label: string }> = [
      { offered: this.offeredQ1, label: '.1' },
      { offered: this.offeredQ2, label: '.2' },
      { offered: this.offeredQ3, label: '.3' },
    ];

    const activeQuarters = quarters.filter((q) => q.offered);

    if (activeQuarters.length === 0) {
      return (
        <Badge variant="neutral" icon={Calendar}>
          Sem oferta regular
        </Badge>
      );
    }

    return (
      <span className="inline-flex flex-wrap items-center gap-1">
        {activeQuarters.map((quarter) => (
          <Badge key={quarter.label} variant="blue" icon={Calendar}>
            {quarter.label}
          </Badge>
        ))}
      </span>
    );
  }
}
