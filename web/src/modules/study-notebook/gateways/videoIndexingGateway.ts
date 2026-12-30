import { httpClient } from '@shared/api/httpClient';
import { IndexedVideoEntity } from '@modules/study-notebook/entities/IndexedVideoEntity';

export interface CreateIndexedVideoInput {
  courseCode: string;
  conceptTitle: string;
  videoUrl: string;
  videoTitle: string;
  timestampSeconds: number;
  note?: string;
}

export const videoIndexingGateway = {
  async listIndexedVideos(
    courseCode?: string,
    concept?: string
  ): Promise<IndexedVideoEntity[]> {
    const params: Record<string, string> = {};
    if (courseCode && courseCode.trim().length > 0) {
      params.courseCode = courseCode.trim();
    }
    if (concept && concept.trim().length > 0) {
      params.concept = concept.trim();
    }

    // eslint-disable-next-line @typescript-eslint/no-explicit-any
    const rawList = await httpClient.get<any[]>(
      '/videos/index',
      Object.keys(params).length > 0 ? params : undefined
    );

    return (Array.isArray(rawList) ? rawList : []).map((item) =>
      IndexedVideoEntity.fromRaw(item)
    );
  },

  async createIndexedVideo(
    payload: CreateIndexedVideoInput
  ): Promise<IndexedVideoEntity> {
    // eslint-disable-next-line @typescript-eslint/no-explicit-any
    const raw = await httpClient.post<any, CreateIndexedVideoInput>(
      '/videos/index',
      payload
    );
    return IndexedVideoEntity.fromRaw(raw);
  },

  async deleteIndexedVideo(id: string): Promise<void> {
    await httpClient.delete('/videos/index', id);
  },
};
