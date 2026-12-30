import { httpClient } from '@shared/api/httpClient';
import { NotebookPageEntity } from '@modules/study-notebook/entities/NotebookPageEntity';

export interface SaveNotebookPageInput {
  courseCode: string;
  conceptTitle: string;
  sceneJson: string;
  latexBlocksJson: string;
  videoUrl?: string;
  videoTimestampSeconds: number;
}

export const notebookGateway = {
  async listNotebookPages(courseCode?: string): Promise<NotebookPageEntity[]> {
    const params = courseCode ? { courseCode } : undefined;
    // eslint-disable-next-line @typescript-eslint/no-explicit-any
    const rawList = await httpClient.get<any[]>('/notebook/pages', params);
    return (Array.isArray(rawList) ? rawList : []).map(
      (item) => new NotebookPageEntity(item)
    );
  },

  async createNotebookPage(
    payload: SaveNotebookPageInput
  ): Promise<NotebookPageEntity> {
    // eslint-disable-next-line @typescript-eslint/no-explicit-any
    const raw = await httpClient.post<any, SaveNotebookPageInput>(
      '/notebook/pages',
      payload
    );
    return new NotebookPageEntity(raw);
  },

  async updateNotebookPage(
    id: string,
    payload: SaveNotebookPageInput
  ): Promise<NotebookPageEntity> {
    // eslint-disable-next-line @typescript-eslint/no-explicit-any
    const raw = await httpClient.put<any, SaveNotebookPageInput>(
      '/notebook/pages',
      id,
      payload
    );
    return new NotebookPageEntity(raw);
  },
};
