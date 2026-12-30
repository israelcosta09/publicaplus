import type { ReactNode } from 'react';

export class NotebookPageEntity {
  public readonly id: string;
  public readonly courseCode: string;
  public readonly conceptTitle: string;
  public readonly sceneJson: string;
  public readonly latexBlocks: string[];
  public readonly videoUrl: string | null;
  public readonly videoTimestampSeconds: number;

  // eslint-disable-next-line @typescript-eslint/no-explicit-any
  constructor(raw: any) {
    this.id = String(raw?.id ?? '');
    this.courseCode = String(raw?.courseCode ?? 'FVV');
    this.conceptTitle = String(raw?.conceptTitle ?? 'Novo Conceito');
    this.sceneJson = typeof raw?.sceneJson === 'string' ? raw.sceneJson : '{}';
    this.latexBlocks = NotebookPageEntity.parseLatexBlocks(
      raw?.latexBlocks ?? raw?.latexBlocksJson
    );
    this.videoUrl =
      typeof raw?.videoUrl === 'string' && raw.videoUrl.trim().length > 0
        ? raw.videoUrl
        : null;
    this.videoTimestampSeconds = Number.isFinite(Number(raw?.videoTimestampSeconds))
      ? Math.max(0, Math.floor(Number(raw.videoTimestampSeconds)))
      : 0;
  }

  private static parseLatexBlocks(value: unknown): string[] {
    const extractExpression = (item: unknown): string => {
      if (typeof item === 'object' && item !== null && 'expression' in item) {
        return String((item as { expression: unknown }).expression ?? '');
      }
      return String(item);
    };

    if (Array.isArray(value)) {
      return value
        .map(extractExpression)
        .filter((item) => item.trim().length > 0);
    }
    if (typeof value === 'string' && value.trim().length > 0) {
      try {
        const parsed = JSON.parse(value);
        if (Array.isArray(parsed)) {
          return parsed
            .map(extractExpression)
            .filter((item) => item.trim().length > 0);
        }
      } catch {
        return [value];
      }
    }
    return [];
  }

  public formattedTimestamp(): string {
    const total = this.videoTimestampSeconds;
    const hours = Math.floor(total / 3600);
    const minutes = Math.floor((total % 3600) / 60);
    const seconds = total % 60;
    const mm = String(minutes).padStart(2, '0');
    const ss = String(seconds).padStart(2, '0');
    return hours > 0 ? `${hours}:${mm}:${ss}` : `${mm}:${ss}`;
  }

  public renderTimestampBadge(): ReactNode {
    return (
      <span className="inline-flex items-center rounded-md bg-slate-900/90 px-2 py-0.5 font-mono text-xs font-semibold text-white">
        {this.formattedTimestamp()}
      </span>
    );
  }
}
