const BASE_URL = import.meta.env.VITE_API_BASE_URL ?? 'http://localhost:8080/api/v1';

let tokenProvider: () => string | null = () => null;

export function setTokenProvider(fn: () => string | null): void {
  tokenProvider = fn;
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

async function request<T>(path: string, options: RequestInit = {}): Promise<T> {
  const token = tokenProvider();
  const headers = new Headers(options.headers);

  if (!headers.has('Content-Type') && options.body !== undefined) {
    headers.set('Content-Type', 'application/json');
  }

  if (token) {
    headers.set('Authorization', `Bearer ${token}`);
  }

  const response = await fetch(`${BASE_URL}${path}`, {
    ...options,
    headers,
  });

  if (!response.ok) {
    let details: unknown;
    try {
      details = await response.json();
    } catch {
      details = await response.text();
    }
    throw new HttpError(
      response.status,
      `HTTP ${response.status} error requesting ${path}`,
      details
    );
  }

  if (response.status === 204) {
    return undefined as T;
  }

  return (await response.json()) as T;
}

/**
 * REST HTTP client aligned with Publica+ backend contract:
 * - POST /resource without `id` in body
 * - PUT /resource/{id} with `id` in route
 * - Authorization: Bearer <token>
 */
export const httpClient = {
  get<T>(path: string): Promise<T> {
    return request<T>(path, { method: 'GET' });
  },

  post<TResponse, TBody extends Record<string, unknown>>(
    path: string,
    body: Omit<TBody, 'id'>
  ): Promise<TResponse> {
    return request<TResponse>(path, {
      method: 'POST',
      body: JSON.stringify(body),
    });
  },

  put<TResponse, TBody extends Record<string, unknown>>(
    resource: string,
    id: string,
    body: Omit<TBody, 'id'>
  ): Promise<TResponse> {
    return request<TResponse>(`${resource}/${encodeURIComponent(id)}`, {
      method: 'PUT',
      body: JSON.stringify(body),
    });
  },

  delete<T = void>(resource: string, id: string): Promise<T> {
    return request<T>(`${resource}/${encodeURIComponent(id)}`, {
      method: 'DELETE',
    });
  },
};
