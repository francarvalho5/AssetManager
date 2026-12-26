export interface Ativo {
  id: number;
  ticker: string;
  nome: string;
  tipo: string;
  precoAtual: number;
  quantidade: number;
}

export interface AtivoRequest {
  ticker: string;
  nome: string;
  tipo: string;
  precoAtual: number;
  quantidade: number;
}

export interface CriarAtivoRequest {
  ticker: string;
  nome: string;
  tipo: string;
  precoAtual?: number | null;
  quantidade: number;
}

export interface QuoteResponse {
  ticker: string;
  price: number;
  currency: string;
  source: string;
  updatedAtUtc: string;
  originalPrice?: number | null;
  originalCurrency?: string | null;
  exchangeRate?: number | null;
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

export interface PosicaoAnalytics {
  ticker: string;
  nome: string;
  tipo: string;
  precoAtual: number;
  quantidade: number;
  valorPosicao: number;
  percentualCarteira: number;
}

export interface AlocacaoPorTipo {
  tipo: string;
  valorTotal: number;
  percentual: number;
  quantidadeAtivos: number;
}

export interface MaiorPosicao {
  ticker: string;
  percentualCarteira: number;
}

export type NivelConcentracao = 'N/A' | 'Baixa' | 'Moderada' | 'Alta';

export interface ConcentracaoCarteira {
  maiorPosicao: MaiorPosicao | null;
  indiceHhi: number;
  nivel: NivelConcentracao;
}

export interface PortfolioAnalytics {
  valorTotal: number;
  totalAtivos: number;
  posicoes: PosicaoAnalytics[];
  alocacaoPorTipo: AlocacaoPorTipo[];
  concentracao: ConcentracaoCarteira;
}
