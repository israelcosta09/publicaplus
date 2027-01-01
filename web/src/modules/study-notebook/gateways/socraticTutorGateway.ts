import { httpClient } from '@shared/api/httpClient';

export type SocraticStage = 'DIAGNOSTIC' | 'EXPLAIN' | 'EXERCISE' | 'FEYNMAN';

export interface SocraticTutorMessage {
  role: 'tutor' | 'student';
  text: string;
}

export interface SocraticTutorTurnRequest {
  courseCode: string;
  conceptTitle: string;
  stage: SocraticStage;
  history: SocraticTutorMessage[];
  studentMessage?: string;
  canvasImageBase64?: string;
  exercisePrompts?: string[];
}

export interface SocraticTutorTurnResponse {
  tutorReply: string;
  nextStage: SocraticStage;
  detectedGaps: string[];
  suggestedLatexFormula?: string | null;
  suggestedExercisePrompt?: string | null;
  masterySignal: 'NEEDS_REVIEW' | 'PROGRESSING' | 'MASTERED';
}

export const socraticTutorGateway = {
  async runTurn(
    payload: SocraticTutorTurnRequest
  ): Promise<SocraticTutorTurnResponse> {
    return httpClient.post<SocraticTutorTurnResponse, SocraticTutorTurnRequest>(
      '/ai/socratic-tutor/turn',
      payload
    );
  },
};
