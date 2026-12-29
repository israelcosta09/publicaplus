import { httpClient } from '@shared/api/httpClient';
import {
  FeynmanSession,
  type FeynmanSessionDTO,
} from '@modules/active-validation/entities/FeynmanSession';

export const feynmanGateway = {
  async submitExplanation(
    conceptTitle: string,
    transcript: string
  ): Promise<FeynmanSession> {
    const dto = await httpClient.post<FeynmanSessionDTO, Record<string, unknown>>(
      '/feynman/sessions',
      { conceptTitle, transcript }
    );
    return new FeynmanSession(dto);
  },
};
