import type {
  Ativo,
  AtivoRequest,
  CriarAtivoRequest,
  LoginRequest,
  LoginResponse,
  PortfolioAnalytics,
  QuoteResponse,
  SincronizacaoCotacoesResult,
} from '../types/ativo';

const API_BASE_URL = (import.meta.env.VITE_API_URL || 'http://localhost:5134').replace(/\/+$/, '');

export class ApiError extends Error {
  status: number;
  fieldErrors?: Record<string, string[]>;

  constructor(status: number, message: string, fieldErrors?: Record<string, string[]>) {
    super(message);
    this.name = 'ApiError';
    this.status = status;
    this.fieldErrors = fieldErrors;
  }
}

async function parseApiError(response: Response): Promise<ApiError> {
  try {
    const data = await response.json();

    if (typeof data?.mensagem === 'string' && data.mensagem.trim() !== '') {
      return new ApiError(response.status, data.mensagem);
    }

    if (data?.errors && typeof data.errors === 'object') {
      const fieldErrors = data.errors as Record<string, string[]>;
      const messages = Object.values(fieldErrors)
        .flat()
        .filter((msg): msg is string => typeof msg === 'string' && msg.trim() !== '');

      if (messages.length > 0) {
        return new ApiError(response.status, messages.join(' '), fieldErrors);
      }
    }

    if (typeof data?.detail === 'string' && data.detail.trim() !== '') {
      return new ApiError(response.status, data.detail);
    }

    if (typeof data?.title === 'string' && data.title.trim() !== '') {
      return new ApiError(response.status, data.title);
    }
  } catch {
    // Ignore JSON parse errors when body is empty or non-JSON.
  }

  return new ApiError(response.status, `Erro HTTP ${response.status}`);
}

export async function login(credentials: LoginRequest): Promise<LoginResponse> {
  const response = await fetch(`${API_BASE_URL}/api/auth/login`, {
    method: 'POST',
    headers: {
      'Content-Type': 'application/json',
    },
    body: JSON.stringify(credentials),
  });

  if (!response.ok) {
    throw await parseApiError(response);
  }

  return response.json() as Promise<LoginResponse>;
}

export async function listarAtivos(token: string, tipo?: string): Promise<Ativo[]> {
  const url = new URL(`${API_BASE_URL}/api/ativos`);
  if (tipo && tipo.trim() !== '') {
    url.searchParams.set('tipo', tipo.trim());
  }

  const response = await fetch(url.toString(), {
    headers: {
      Authorization: `Bearer ${token}`,
    },
  });

  if (!response.ok) {
    throw await parseApiError(response);
  }

  return response.json() as Promise<Ativo[]>;
}

export async function criarAtivo(token: string, payload: CriarAtivoRequest): Promise<Ativo> {
  const response = await fetch(`${API_BASE_URL}/api/ativos`, {
    method: 'POST',
    headers: {
      'Content-Type': 'application/json',
      Authorization: `Bearer ${token}`,
    },
    body: JSON.stringify(payload),
  });

  if (!response.ok) {
    throw await parseApiError(response);
  }

  return response.json() as Promise<Ativo>;
}

export async function atualizarAtivo(
  token: string,
  id: number,
  payload: AtivoRequest
): Promise<void> {
  const response = await fetch(`${API_BASE_URL}/api/ativos/${id}`, {
    method: 'PUT',
    headers: {
      'Content-Type': 'application/json',
      Authorization: `Bearer ${token}`,
    },
    body: JSON.stringify(payload),
  });

  if (!response.ok) {
    throw await parseApiError(response);
  }
}

export async function removerAtivo(token: string, id: number): Promise<void> {
  const response = await fetch(`${API_BASE_URL}/api/ativos/${id}`, {
    method: 'DELETE',
    headers: {
      Authorization: `Bearer ${token}`,
    },
  });

  if (!response.ok) {
    throw await parseApiError(response);
  }
}

export async function buscarCotacao(token: string, ticker: string): Promise<QuoteResponse> {
  const normalized = ticker.trim().toUpperCase();
  const response = await fetch(
    `${API_BASE_URL}/api/ativos/cotacao/${encodeURIComponent(normalized)}`,
    {
      headers: {
        Authorization: `Bearer ${token}`,
      },
    }
  );

  if (!response.ok) {
    throw await parseApiError(response);
  }

  return response.json() as Promise<QuoteResponse>;
}

export async function atualizarCotacoes(token: string): Promise<SincronizacaoCotacoesResult> {
  const response = await fetch(`${API_BASE_URL}/api/ativos/atualizar-cotacoes`, {
    method: 'POST',
    headers: {
      Authorization: `Bearer ${token}`,
    },
  });

  if (!response.ok) {
    throw await parseApiError(response);
  }

  return response.json() as Promise<SincronizacaoCotacoesResult>;
}

export async function obterAnalytics(token: string): Promise<PortfolioAnalytics> {
  const response = await fetch(`${API_BASE_URL}/api/ativos/analytics`, {
    headers: {
      Authorization: `Bearer ${token}`,
    },
  });

  if (!response.ok) {
    throw await parseApiError(response);
  }

  return response.json() as Promise<PortfolioAnalytics>;
}
