import type { ReactNode } from 'react';

export class IndexedVideoEntity {
  public readonly id: string;
  public readonly courseCode: string;
  public readonly conceptTitle: string;
  public readonly videoUrl: string;
  public readonly videoTitle: string;
  public readonly timestampSeconds: number;
  public readonly note: string;
  public readonly updatedAt: string;

  constructor(params: {
    id: string;
    courseCode: string;
    conceptTitle: string;
    videoUrl: string;
    videoTitle: string;
    timestampSeconds: number;
    note: string;
    updatedAt: string;
  }) {
    this.id = params.id;
    this.courseCode = params.courseCode;
    this.conceptTitle = params.conceptTitle;
    this.videoUrl = params.videoUrl;
    this.videoTitle = params.videoTitle;
    this.timestampSeconds = params.timestampSeconds;
    this.note = params.note;
    this.updatedAt = params.updatedAt;
  }

  // eslint-disable-next-line @typescript-eslint/no-explicit-any
  public static fromRaw(raw: any): IndexedVideoEntity {
    return new IndexedVideoEntity({
      id: String(raw?.id ?? ''),
      courseCode: String(raw?.courseCode ?? ''),
      conceptTitle: String(raw?.conceptTitle ?? ''),
      videoUrl: String(raw?.videoUrl ?? ''),
      videoTitle: String(raw?.videoTitle ?? 'Marcador de videoaula'),
      timestampSeconds: Number.isFinite(Number(raw?.timestampSeconds))
        ? Math.max(0, Math.floor(Number(raw?.timestampSeconds)))
        : 0,
      note: typeof raw?.note === 'string' ? raw.note : '',
      updatedAt:
        typeof raw?.updatedAt === 'string'
          ? raw.updatedAt
          : new Date().toISOString(),
    });
  }

  public formattedTimestamp(): string {
    const total = this.timestampSeconds;
    const hours = Math.floor(total / 3600);
    const minutes = Math.floor((total % 3600) / 60);
    const seconds = total % 60;
    const mm = String(minutes).padStart(2, '0');
    const ss = String(seconds).padStart(2, '0');
    return hours > 0 ? `${hours}:${mm}:${ss}` : `${mm}:${ss}`;
  }

  public renderTimestampBadge(): ReactNode {
    return (
      <span className="inline-flex items-center rounded bg-slate-900/90 px-1.5 py-0.5 font-mono text-[10px] font-semibold text-white">
        {this.formattedTimestamp()}
      </span>
    );
  }
}
