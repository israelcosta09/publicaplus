import { BookOpen, Clock, Hash } from 'lucide-react';
import type { CatalogCourse } from '@modules/curriculum-catalog/entities/CatalogCourse';

export interface CatalogCourseCardProps {
  course: CatalogCourse;
  onSelect: (course: CatalogCourse) => void;
}

export function CatalogCourseCard({ course, onSelect }: CatalogCourseCardProps) {
  return (
    <button
      type="button"
      onClick={() => onSelect(course)}
      className="group flex w-full flex-col justify-between rounded-xl border border-notebook-rule bg-white/85 p-4 text-left shadow-sm transition-all hover:border-notebook-accent hover:bg-white hover:shadow-md focus:outline-none focus:ring-2 focus:ring-notebook-accent/40"
    >
      <div className="space-y-2.5">
        <div className="flex flex-wrap items-center justify-between gap-2">
          <span className="inline-flex items-center gap-1 rounded-md bg-notebook-paper px-2 py-0.5 font-mono text-xs font-semibold text-notebook-accent border border-notebook-rule">
            <Hash className="h-3.5 w-3.5" aria-hidden="true" />
            {course.code}
          </span>
          {course.renderCategoryBadge()}
        </div>

        <h2 className="text-base font-semibold leading-snug text-notebook-ink group-hover:text-notebook-accent transition-colors">
          {course.name}
        </h2>
      </div>

      <div className="mt-4 flex flex-wrap items-center justify-between gap-2 border-t border-notebook-rule/70 pt-3">
        <div className="flex items-center gap-3 text-xs text-notebook-graphite">
          <span className="inline-flex items-center gap-1 font-medium">
            <Clock className="h-3.5 w-3.5 text-notebook-accent" aria-hidden="true" />
            T-P-E-I: {course.tpeiLabel()}
          </span>
          <span className="inline-flex items-center gap-1 font-medium">
            <BookOpen className="h-3.5 w-3.5 text-notebook-accent" aria-hidden="true" />
            {course.cpCredits()} CP
          </span>
        </div>

        <div>{course.renderOfferBadges()}</div>
      </div>
    </button>
  );
}
