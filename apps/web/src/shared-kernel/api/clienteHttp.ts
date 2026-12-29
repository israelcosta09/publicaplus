const BASE_URL = import.meta.env.VITE_API_BASE_URL ?? 'http://localhost:8080/api/v1';

let provedorToken: () => string | null = () => null;

export function configurarProvedorToken(fn: () => string | null): void {
  provedorToken = fn;
}

export class ErroHttp extends Error {
  constructor(
    public readonly status: number,
    message: string,
    public readonly detalhes?: unknown
  ) {
    super(message);
    this.name = 'ErroHttp';
  }
}

async function requisitar<T>(
  caminho: string,
  opcoes: RequestInit = {}
): Promise<T> {
  const token = provedorToken();
  const headers = new Headers(opcoes.headers);

  if (!headers.has('Content-Type') && opcoes.body !== undefined) {
    headers.set('Content-Type', 'application/json');
  }

  if (token) {
    headers.set('Authorization', `Bearer ${token}`);
  }

  const resposta = await fetch(`${BASE_URL}${caminho}`, {
    ...opcoes,
    headers,
  });

  if (!resposta.ok) {
    let detalhes: unknown;
    try {
      detalhes = await resposta.json();
    } catch {
      detalhes = await resposta.text();
    }
    throw new ErroHttp(
      resposta.status,
      `Erro HTTP ${resposta.status} ao acessar ${caminho}`,
      detalhes
    );
  }

  if (resposta.status === 204) {
    return undefined as T;
  }

  return (await resposta.json()) as T;
}

/**
 * Cliente HTTP REST aderente ao contrato do Publica+:
 * - POST /recurso sem `id` no body
 * - PUT /recurso/{id} com `id` na rota
 * - Authorization: Bearer <token>
 */
export const clienteHttp = {
  get<T>(caminho: string): Promise<T> {
    return requisitar<T>(caminho, { method: 'GET' });
  },

  post<TResposta, TCorpo extends Record<string, unknown>>(
    caminho: string,
    corpo: Omit<TCorpo, 'id'>
  ): Promise<TResposta> {
    return requisitar<TResposta>(caminho, {
      method: 'POST',
      body: JSON.stringify(corpo),
    });
  },

  put<TResposta, TCorpo extends Record<string, unknown>>(
    recurso: string,
    id: string,
    corpo: Omit<TCorpo, 'id'>
  ): Promise<TResposta> {
    return requisitar<TResposta>(`${recurso}/${encodeURIComponent(id)}`, {
      method: 'PUT',
      body: JSON.stringify(corpo),
    });
  },

  delete<T = void>(recurso: string, id: string): Promise<T> {
    return requisitar<T>(`${recurso}/${encodeURIComponent(id)}`, {
      method: 'DELETE',
    });
  },
};
