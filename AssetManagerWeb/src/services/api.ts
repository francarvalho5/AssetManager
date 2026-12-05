import type { Ativo, LoginRequest, LoginResponse } from '../types/ativo';

const API_BASE_URL = (import.meta.env.VITE_API_URL || 'http://localhost:5134').replace(/\/+$/, '');

export class ApiError extends Error {
  status: number;

  constructor(status: number, message: string) {
    super(message);
    this.name = 'ApiError';
    this.status = status;
  }
}

async function parseErrorMessage(response: Response): Promise<string> {
  try {
    const data = await response.json();
    if (typeof data?.mensagem === 'string') return data.mensagem;
    if (typeof data?.detail === 'string') return data.detail;
    if (typeof data?.title === 'string') return data.title;
  } catch {
    // Ignore JSON parse errors when body is empty or non-JSON.
  }

  return `Erro HTTP ${response.status}`;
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
    throw new ApiError(response.status, await parseErrorMessage(response));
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
    throw new ApiError(response.status, await parseErrorMessage(response));
  }

  return response.json() as Promise<Ativo[]>;
}
