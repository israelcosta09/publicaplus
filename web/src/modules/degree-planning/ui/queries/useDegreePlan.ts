import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import {
  createManualDegreePlan,
  getDegreePlan,
  getDegreeSummary,
  importSigaaPdf,
  listAdjustmentHistory,
  recordCourseStatus,
  undoLastAdjustment,
  type CourseGrade,
  type DegreePlanMetaPayload,
} from '../../gateways/degreePlanningGateway';
import type { PlannedCourseStatus } from '../../entities/PlannedCourse';

export const DEGREE_PLAN_QUERY_KEY = ['degree-plan'] as const;
export const DEGREE_SUMMARY_QUERY_KEY = ['degree-summary'] as const;
export const DEGREE_HISTORY_QUERY_KEY = ['degree-history'] as const;

export function useDegreePlan() {
  return useQuery({
    queryKey: DEGREE_PLAN_QUERY_KEY,
    queryFn: getDegreePlan,
  });
}

export function useDegreeSummary() {
  return useQuery({
    queryKey: DEGREE_SUMMARY_QUERY_KEY,
    queryFn: getDegreeSummary,
  });
}

export function useAdjustmentHistory() {
  return useQuery({
    queryKey: DEGREE_HISTORY_QUERY_KEY,
    queryFn: listAdjustmentHistory,
  });
}

export function useCreateManualDegreePlan() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (payload: DegreePlanMetaPayload) =>
      createManualDegreePlan(payload),
    onSuccess: (plan) => {
      queryClient.setQueryData(DEGREE_PLAN_QUERY_KEY, plan);
      void queryClient.invalidateQueries({ queryKey: DEGREE_PLAN_QUERY_KEY });
      void queryClient.invalidateQueries({ queryKey: DEGREE_SUMMARY_QUERY_KEY });
      void queryClient.invalidateQueries({ queryKey: DEGREE_HISTORY_QUERY_KEY });
    },
  });
}

export function useImportSigaaPdf() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: ({
      file,
      meta,
    }: {
      file: File;
      meta: DegreePlanMetaPayload;
    }) => importSigaaPdf(file, meta),
    onSuccess: (plan) => {
      queryClient.setQueryData(DEGREE_PLAN_QUERY_KEY, plan);
      void queryClient.invalidateQueries({ queryKey: DEGREE_PLAN_QUERY_KEY });
      void queryClient.invalidateQueries({ queryKey: DEGREE_SUMMARY_QUERY_KEY });
      void queryClient.invalidateQueries({ queryKey: DEGREE_HISTORY_QUERY_KEY });
    },
  });
}

export function useRecordCourseStatus() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: ({
      courseId,
      status,
      grade,
    }: {
      courseId: string;
      status: PlannedCourseStatus;
      grade?: CourseGrade;
    }) => recordCourseStatus(courseId, status, grade),
    onSuccess: (plan) => {
      queryClient.setQueryData(DEGREE_PLAN_QUERY_KEY, plan);
      void queryClient.invalidateQueries({ queryKey: DEGREE_PLAN_QUERY_KEY });
      void queryClient.invalidateQueries({ queryKey: DEGREE_SUMMARY_QUERY_KEY });
      void queryClient.invalidateQueries({ queryKey: DEGREE_HISTORY_QUERY_KEY });
    },
  });
}

export function useUndoLastAdjustment() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: () => undoLastAdjustment(),
    onSuccess: (plan) => {
      queryClient.setQueryData(DEGREE_PLAN_QUERY_KEY, plan);
      void queryClient.invalidateQueries({ queryKey: DEGREE_PLAN_QUERY_KEY });
      void queryClient.invalidateQueries({ queryKey: DEGREE_SUMMARY_QUERY_KEY });
      void queryClient.invalidateQueries({ queryKey: DEGREE_HISTORY_QUERY_KEY });
    },
  });
}
