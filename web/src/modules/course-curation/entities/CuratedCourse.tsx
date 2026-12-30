import type { ReactNode } from 'react';
import { FileText, Sparkles } from 'lucide-react';
import { Badge } from '@shared/ui/atoms/Badge';

export type SyllabusSource = 'AI' | 'PDF' | 'TEXT' | 'MANUAL';

export interface CuratedConcept {
  id?: string;
  title: string;
  orderIndex: number;
  confirmed: boolean;
}

/**
 * Rich frontend domain entity for a curated course and its concept division.
 */
export class CuratedCourse {
  public readonly id: string;
  public readonly courseCode: string;
  public readonly courseName: string;
  public readonly quarter: string;
  public readonly syllabusSource: SyllabusSource;
  public readonly concepts: CuratedConcept[];

  // eslint-disable-next-line @typescript-eslint/no-explicit-any
  constructor(raw: any) {
    this.id = String(raw?.id ?? '');
    this.courseCode = String(raw?.courseCode ?? '');
    this.courseName = String(raw?.courseName ?? '');
    this.quarter = String(raw?.quarter ?? '');
    const rawSource = String(raw?.syllabusSource ?? '').toUpperCase();
    this.syllabusSource =
      rawSource === 'PDF' ||
      rawSource === 'TEXT' ||
      rawSource === 'MANUAL' ||
      rawSource === 'AI'
        ? rawSource
        : 'AI';
    this.concepts = Array.isArray(raw?.concepts)
      ? // eslint-disable-next-line @typescript-eslint/no-explicit-any
        raw.concepts.map((concept: any, index: number) => ({
          id: concept?.id ? String(concept.id) : undefined,
          title: String(concept?.title ?? ''),
          orderIndex:
            typeof concept?.orderIndex === 'number'
              ? concept.orderIndex
              : index + 1,
          confirmed: Boolean(concept?.confirmed ?? true),
        }))
      : [];
  }

  renderSourceBadge(): ReactNode {
    if (this.syllabusSource === 'PDF') {
      return (
        <Badge variant="purple" icon={FileText}>
          Plano de Ensino em PDF
        </Badge>
      );
    }

    return (
      <Badge variant="blue" icon={Sparkles}>
        Busca automática por IA
      </Badge>
    );
  }
}
