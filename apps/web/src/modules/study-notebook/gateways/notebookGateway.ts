import { httpClient } from '@shared/api/httpClient';
import {
  NotebookNote,
  type NotebookNoteDTO,
} from '@modules/study-notebook/entities/NotebookNote';

export const notebookGateway = {
  async listNotes(courseId: string): Promise<NotebookNote[]> {
    const dtos = await httpClient.get<NotebookNoteDTO[]>(
      `/notebook/courses/${encodeURIComponent(courseId)}/notes`
    );
    return dtos.map((dto) => new NotebookNote(dto));
  },
};
