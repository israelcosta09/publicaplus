import { axiosInstance, httpClient } from '@shared/api/httpClient';
import {
  MindMapNodeEntity,
  type MasteryStatus,
} from '@modules/review-reminders/entities/MindMapNodeEntity';
import {
  ExamReviewSessionEntity,
  type ExamReviewSessionStatus,
} from '@modules/review-reminders/entities/ExamReviewSessionEntity';

export interface CreateMindMapNodeInput {
  courseCode: string;
  conceptTitle: string;
  parentNodeId?: string | null;
  masteryStatus: MasteryStatus;
  notes?: string | null;
}

export interface UpdateMindMapNodeInput {
  courseCode: string;
  conceptTitle: string;
  parentNodeId?: string | null;
  masteryStatus: MasteryStatus;
  notes?: string | null;
}

export interface CreateExamReviewSessionInput {
  courseCode: string;
  title: string;
  examDate?: string | null;
  focusConceptsJson: string;
}

export interface UpdateExamReviewSessionInput {
  status: ExamReviewSessionStatus;
  title?: string;
  examDate?: string | null;
  focusConceptsJson?: string;
}

export async function listMindMapNodes(
  courseCode?: string
): Promise<MindMapNodeEntity[]> {
  const params: Record<string, unknown> = {};
  if (courseCode && courseCode.trim()) {
    params.courseCode = courseCode.trim();
  }

  const rawList = await httpClient.get<any[]>('/mindmap/nodes', params);
  return Array.isArray(rawList)
    ? rawList.map((raw) => MindMapNodeEntity.fromRaw(raw))
    : [];
}

export async function createMindMapNode(
  payload: CreateMindMapNodeInput
): Promise<MindMapNodeEntity> {
  const raw = await httpClient.post<any, Record<string, unknown>>(
    '/mindmap/nodes',
    {
      courseCode: payload.courseCode,
      conceptTitle: payload.conceptTitle,
      parentNodeId: payload.parentNodeId ?? null,
      masteryStatus: payload.masteryStatus,
      notes: payload.notes ?? null,
    }
  );
  return MindMapNodeEntity.fromRaw(raw);
}

export async function updateMindMapNode(
  id: string,
  payload: UpdateMindMapNodeInput
): Promise<MindMapNodeEntity> {
  const raw = await httpClient.put<any, Record<string, unknown>>(
    '/mindmap/nodes',
    id,
    {
      courseCode: payload.courseCode,
      conceptTitle: payload.conceptTitle,
      parentNodeId: payload.parentNodeId ?? null,
      masteryStatus: payload.masteryStatus,
      notes: payload.notes ?? null,
    }
  );
  return MindMapNodeEntity.fromRaw(raw);
}

export async function deleteMindMapNode(id: string): Promise<void> {
  await httpClient.delete('/mindmap/nodes', id);
}

export async function listExamReviewSessions(
  courseCode?: string
): Promise<ExamReviewSessionEntity[]> {
  const params: Record<string, unknown> = {};
  if (courseCode && courseCode.trim()) {
    params.courseCode = courseCode.trim();
  }

  const rawList = await httpClient.get<any[]>('/exam-review/sessions', params);
  return Array.isArray(rawList)
    ? rawList.map((raw) => ExamReviewSessionEntity.fromRaw(raw))
    : [];
}

function toIsoDateString(value?: string | null): string {
  if (!value || !value.trim()) {
    return new Date(Date.now() + 7 * 86400000).toISOString();
  }
  const trimmed = value.trim();
  const parsed = new Date(trimmed);
  if (Number.isNaN(parsed.getTime())) {
    return new Date(Date.now() + 7 * 86400000).toISOString();
  }
  return parsed.toISOString();
}

export async function createExamReviewSession(
  payload: CreateExamReviewSessionInput
): Promise<ExamReviewSessionEntity> {
  const raw = await httpClient.post<any, Record<string, unknown>>(
    '/exam-review/sessions',
    {
      courseCode: payload.courseCode,
      title: payload.title,
      targetExamDate: toIsoDateString(payload.examDate),
      focusConceptsJson: payload.focusConceptsJson,
    }
  );
  return ExamReviewSessionEntity.fromRaw(raw);
}

export async function completeExamReviewSession(
  id: string,
  payload?: Partial<UpdateExamReviewSessionInput>
): Promise<ExamReviewSessionEntity> {
  const response = await axiosInstance.put<any>(
    `/exam-review/sessions/${encodeURIComponent(id)}/completion`,
    payload ?? {}
  );
  return ExamReviewSessionEntity.fromRaw(response.data);
}

export const mindMapGateway = {
  listMindMapNodes,
  createMindMapNode,
  updateMindMapNode,
  deleteMindMapNode,
  listExamReviewSessions,
  createExamReviewSession,
  completeExamReviewSession,
};
