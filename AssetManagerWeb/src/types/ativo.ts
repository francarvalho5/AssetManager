export interface Ativo {
  id: number;
  ticker: string;
  nome: string;
  tipo: string;
  precoAtual: number;
}

export interface AtivoRequest {
  ticker: string;
  nome: string;
  tipo: string;
  precoAtual: number;
}

export interface LoginRequest {
  username: string;
  password: string;
}

export interface LoginResponse {
  token: string;
  expiresAtUtc: string;
}

export interface SincronizacaoCotacoesResult {
  totalAtivos: number;
  atualizados: number;
  naoEncontrados: string[];
}
