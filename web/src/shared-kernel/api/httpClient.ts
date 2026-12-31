import axios, { AxiosError, type AxiosInstance } from 'axios';

const DEFAULT_API_HOST =
  typeof window !== 'undefined' ? window.location.hostname : 'localhost';
const IS_CLOUDFLARE_TUNNEL =
  typeof window !== 'undefined' &&
  window.location.hostname.endsWith('.trycloudflare.com');
const BASE_URL = IS_CLOUDFLARE_TUNNEL
  ? '/api/v1'
  : (import.meta.env.VITE_API_BASE_URL ??
      `http://${DEFAULT_API_HOST}:5103/api/v1`);

let tokenProvider: () => string | null = () => null;

export function setTokenProvider(fn: () => string | null): void {
  tokenProvider = fn;
}

export function getAuthToken(): string | null {
  return tokenProvider();
}

export class HttpError extends Error {
  constructor(
    public readonly status: number,
    message: string,
    public readonly details?: unknown
  ) {
    super(message);
    this.name = 'HttpError';
  }
}

export const axiosInstance: AxiosInstance = axios.create({
  baseURL: BASE_URL,
  headers: {
    'Content-Type': 'application/json',
  },
});

axiosInstance.interceptors.request.use((config) => {
  const token = tokenProvider();
  if (token) {
    config.headers.set('Authorization', `Bearer ${token}`);
  }
  return config;
});

axiosInstance.interceptors.response.use(
  (response) => response,
  (error: AxiosError) => {
    const status = error.response?.status ?? 0;
    const path = error.config?.url ?? '';
    return Promise.reject(
      new HttpError(
        status,
        `HTTP ${status} error requesting ${path}`,
        error.response?.data
      )
    );
  }
);

/**
 * REST HTTP client aligned with Publica+ backend contract:
 * - POST /resource without `id` in body
 * - PUT /resource/{id} with `id` in route
 * - Authorization: Bearer <token> injected automatically by Axios request interceptor
 */
export const httpClient = {
  async get<T>(path: string, params?: Record<string, unknown>): Promise<T> {
    const response = await axiosInstance.get<T>(path, { params });
    return response.data;
  },

  async post<TResponse, TBody extends object>(
    path: string,
    body: Omit<TBody, 'id'>
  ): Promise<TResponse> {
    const response = await axiosInstance.post<TResponse>(path, body);
    return response.data;
  },

  async put<TResponse, TBody extends object>(
    resource: string,
    id: string,
    body: Omit<TBody, 'id'>
  ): Promise<TResponse> {
    const response = await axiosInstance.put<TResponse>(
      `${resource}/${encodeURIComponent(id)}`,
      body
    );
    return response.data;
  },

  async delete<T = void>(resource: string, id: string): Promise<T> {
    const response = await axiosInstance.delete<T>(
      `${resource}/${encodeURIComponent(id)}`
    );
    return response.data;
  },
};
