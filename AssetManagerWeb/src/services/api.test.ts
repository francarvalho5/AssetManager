import { afterEach, describe, expect, it, vi } from 'vitest';
import {
  ApiError,
  atualizarCotacoes,
  buscarCotacao,
  criarAtivo,
  listarAtivos,
  obterAnalytics,
} from './api';

describe('services/api', () => {
  afterEach(() => {
    vi.restoreAllMocks();
  });

  it('envia header Bearer e query param tipo ao listar ativos', async () => {
    const fetchMock = vi.spyOn(globalThis, 'fetch').mockResolvedValue(
      new Response(JSON.stringify([]), {
        status: 200,
        headers: { 'Content-Type': 'application/json' },
      })
    );

    const resultado = await listarAtivos('jwt-token-123', '  FII  ');

    expect(resultado).toEqual([]);
    expect(fetchMock).toHaveBeenCalledTimes(1);
    const [calledUrl, options] = fetchMock.mock.calls[0];
    expect(String(calledUrl)).toMatch(/\/api\/ativos\?tipo=FII$/);
    expect(options?.headers).toEqual({
      Authorization: 'Bearer jwt-token-123',
    });
  });

  it('extrai fieldErrors de ValidationProblemDetails (400)', async () => {
    vi.spyOn(globalThis, 'fetch').mockResolvedValue(
      new Response(
        JSON.stringify({
          title: 'One or more validation errors occurred.',
          status: 400,
          errors: {
            Ticker: ['Ticker é obrigatório.'],
            PrecoAtual: ['Preço deve ser maior que zero.'],
          },
        }),
        {
          status: 400,
          headers: { 'Content-Type': 'application/problem+json' },
        }
      )
    );

    await expect(
      criarAtivo('jwt-token-123', {
        ticker: '',
        nome: 'Teste',
        tipo: 'Acao',
        precoAtual: 0,
        quantidade: 0,
      })
    ).rejects.toSatisfy((err: unknown) => {
      expect(err).toBeInstanceOf(ApiError);
      const apiErr = err as ApiError;
      expect(apiErr.status).toBe(400);
      expect(apiErr.message).toContain('Ticker é obrigatório.');
      expect(apiErr.fieldErrors?.Ticker).toEqual(['Ticker é obrigatório.']);
      return true;
    });
  });

  it('extrai mensagem amigável em conflito de duplicidade (409)', async () => {
    vi.spyOn(globalThis, 'fetch').mockResolvedValue(
      new Response(
        JSON.stringify({
          mensagem: "Já existe um ativo cadastrado com o ticker 'PETR4'.",
        }),
        {
          status: 409,
          headers: { 'Content-Type': 'application/json' },
        }
      )
    );

    await expect(
      criarAtivo('jwt-token-123', {
        ticker: 'PETR4',
        nome: 'Petrobras PN',
        tipo: 'Acao',
        precoAtual: 38.5,
        quantidade: 10,
      })
    ).rejects.toMatchObject({
      status: 409,
      message: "Já existe um ativo cadastrado com o ticker 'PETR4'.",
    });
  });

  it('lança ApiError 401 quando sessão está expirada', async () => {
    vi.spyOn(globalThis, 'fetch').mockResolvedValue(
      new Response('', { status: 401 })
    );

    await expect(listarAtivos('token-expirado')).rejects.toMatchObject({
      status: 401,
      message: 'Erro HTTP 401',
    });
  });

  it('sincroniza cotações via POST autenticado e retorna resumo', async () => {
    const resumoEsperado = {
      totalAtivos: 2,
      atualizados: 1,
      naoEncontrados: ['INEXIST99'],
    };

    const fetchMock = vi.spyOn(globalThis, 'fetch').mockResolvedValue(
      new Response(JSON.stringify(resumoEsperado), {
        status: 200,
        headers: { 'Content-Type': 'application/json' },
      })
    );

    const resultado = await atualizarCotacoes('jwt-token-123');

    expect(resultado).toEqual(resumoEsperado);
    const [calledUrl, options] = fetchMock.mock.calls[0];
    expect(String(calledUrl)).toMatch(/\/api\/ativos\/atualizar-cotacoes$/);
    expect(options?.method).toBe('POST');
    expect(options?.headers).toEqual({
      Authorization: 'Bearer jwt-token-123',
    });
  });

  it('obtém resumo de analytics via GET autenticado', async () => {
    const analyticsEsperado = {
      valorTotal: 5450,
      totalAtivos: 2,
      posicoes: [],
      alocacaoPorTipo: [
        { tipo: 'Acao', valorTotal: 3850, percentual: 70.64, quantidadeAtivos: 1 },
      ],
      concentracao: {
        maiorPosicao: { ticker: 'PETR4', percentualCarteira: 70.64 },
        indiceHhi: 5852.2,
        nivel: 'Alta',
      },
    };

    const fetchMock = vi.spyOn(globalThis, 'fetch').mockResolvedValue(
      new Response(JSON.stringify(analyticsEsperado), {
        status: 200,
        headers: { 'Content-Type': 'application/json' },
      })
    );

    const resultado = await obterAnalytics('jwt-token-123');

    expect(resultado).toEqual(analyticsEsperado);
    const [calledUrl, options] = fetchMock.mock.calls[0];
    expect(String(calledUrl)).toMatch(/\/api\/ativos\/analytics$/);
    expect(options?.headers).toEqual({
      Authorization: 'Bearer jwt-token-123',
    });
  });

  it('extrai detail de ProblemDetails quando analytics retorna 503', async () => {
    vi.spyOn(globalThis, 'fetch').mockResolvedValue(
      new Response(
        JSON.stringify({
          title: 'Serviço de analytics indisponível',
          status: 503,
          detail: 'O serviço de analytics está indisponível no momento.',
        }),
        {
          status: 503,
          headers: { 'Content-Type': 'application/problem+json' },
        }
      )
    );

    await expect(obterAnalytics('jwt-token-123')).rejects.toMatchObject({
      status: 503,
      message: 'O serviço de analytics está indisponível no momento.',
    });
  });

  it('busca cotação por ticker normalizado via GET autenticado', async () => {
    const cotacaoEsperada = {
      ticker: 'PETR4',
      price: 38.5,
      currency: 'BRL',
      source: 'YahooFinance',
      updatedAtUtc: '2026-12-24T21:50:00Z',
    };

    const fetchMock = vi.spyOn(globalThis, 'fetch').mockResolvedValue(
      new Response(JSON.stringify(cotacaoEsperada), {
        status: 200,
        headers: { 'Content-Type': 'application/json' },
      })
    );

    const resultado = await buscarCotacao('jwt-token-123', '  petr4 ');

    expect(resultado).toEqual(cotacaoEsperada);
    const [calledUrl, options] = fetchMock.mock.calls[0];
    expect(String(calledUrl)).toMatch(/\/api\/ativos\/cotacao\/PETR4$/);
    expect(options?.headers).toEqual({
      Authorization: 'Bearer jwt-token-123',
    });
  });

  it('extrai detail de ProblemDetails quando buscarCotacao retorna 404', async () => {
    vi.spyOn(globalThis, 'fetch').mockResolvedValue(
      new Response(
        JSON.stringify({
          title: 'Cotação não encontrada',
          status: 404,
          detail: "Não foi possível encontrar uma cotação válida para o ticker 'NAOEXISTE'.",
        }),
        {
          status: 404,
          headers: { 'Content-Type': 'application/problem+json' },
        }
      )
    );

    await expect(buscarCotacao('jwt-token-123', 'NAOEXISTE')).rejects.toMatchObject({
      status: 404,
      message: "Não foi possível encontrar uma cotação válida para o ticker 'NAOEXISTE'.",
    });
  });

  it('envia precoAtual null no criarAtivo e extrai detail de ProblemDetails em 422', async () => {
    const fetchMock = vi.spyOn(globalThis, 'fetch').mockResolvedValue(
      new Response(
        JSON.stringify({
          title: 'Cotação não encontrada',
          status: 422,
          detail:
            "Não foi possível obter a cotação automática para o ticker 'INVALIDO99'. Informe o preço manualmente.",
        }),
        {
          status: 422,
          headers: { 'Content-Type': 'application/problem+json' },
        }
      )
    );

    await expect(
      criarAtivo('jwt-token-123', {
        ticker: 'INVALIDO99',
        nome: 'Ativo Inexistente',
        tipo: 'Acao',
        precoAtual: null,
        quantidade: 10,
      })
    ).rejects.toMatchObject({
      status: 422,
      message:
        "Não foi possível obter a cotação automática para o ticker 'INVALIDO99'. Informe o preço manualmente.",
    });

    const [, options] = fetchMock.mock.calls[0];
    expect(JSON.parse(String(options?.body))).toEqual({
      ticker: 'INVALIDO99',
      nome: 'Ativo Inexistente',
      tipo: 'Acao',
      precoAtual: null,
      quantidade: 10,
    });
  });
});
