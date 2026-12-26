import { fireEvent, render, screen, waitFor } from '@testing-library/react';
import { describe, expect, it, vi } from 'vitest';
import { ApiError } from '../services/api';
import type { QuoteResponse } from '../types/ativo';
import { AtivoForm } from './AtivoForm';

describe('components/AtivoForm', () => {
  it('normaliza dados ao cadastrar ativo e limpa o formulário após sucesso', async () => {
    const onSubmit = vi.fn().mockResolvedValue(true);

    render(
      <AtivoForm
        ativoEmEdicao={null}
        submitting={false}
        error={null}
        onSubmit={onSubmit}
        onCancelEdit={vi.fn()}
      />
    );

    const tickerInput = screen.getByLabelText('Ticker');
    const nomeInput = screen.getByLabelText('Nome');
    const tipoInput = screen.getByLabelText('Tipo');
    const precoInput = screen.getByLabelText('Preço Atual (R$)');
    const quantidadeInput = screen.getByLabelText('Quantidade');

    fireEvent.change(tickerInput, { target: { value: ' petr4 ' } });
    fireEvent.change(nomeInput, { target: { value: ' Petrobras PN ' } });
    fireEvent.change(tipoInput, { target: { value: ' Acao ' } });
    fireEvent.change(precoInput, { target: { value: '38.50' } });
    fireEvent.change(quantidadeInput, { target: { value: '12.5' } });

    fireEvent.click(screen.getByRole('button', { name: 'Cadastrar ativo' }));

    await waitFor(() => {
      expect(onSubmit).toHaveBeenCalledWith({
        ticker: 'PETR4',
        nome: 'Petrobras PN',
        tipo: 'Acao',
        precoAtual: 38.5,
        quantidade: 12.5,
      });
    });

    expect(tickerInput).toHaveValue('');
    expect(nomeInput).toHaveValue('');
    expect(tipoInput).toHaveValue('');
    expect(precoInput).toHaveValue(null);
    expect(quantidadeInput).toHaveValue(null);
  });

  it('carrega dados iniciais no modo edição e aciona cancelar edição', () => {
    const onCancelEdit = vi.fn();

    render(
      <AtivoForm
        ativoEmEdicao={{
          id: 7,
          ticker: 'HGLG11',
          nome: 'CSHG Logística',
          tipo: 'FII',
          precoAtual: 160.25,
          quantidade: 15,
        }}
        submitting={false}
        error={null}
        onSubmit={vi.fn().mockResolvedValue(true)}
        onCancelEdit={onCancelEdit}
      />
    );

    expect(screen.getByText('Editar Ativo — HGLG11')).toBeInTheDocument();
    expect(screen.getByLabelText('Ticker')).toHaveValue('HGLG11');
    expect(screen.getByLabelText('Nome')).toHaveValue('CSHG Logística');
    expect(screen.getByLabelText('Tipo')).toHaveValue('FII');
    expect(screen.getByLabelText('Preço Atual (R$)')).toHaveValue(160.25);
    expect(screen.getByLabelText('Quantidade')).toHaveValue(15);

    fireEvent.click(screen.getByRole('button', { name: 'Cancelar edição' }));
    expect(onCancelEdit).toHaveBeenCalledTimes(1);
  });

  it('exibe erro geral e erros de validação por campo (case-insensitive)', () => {
    render(
      <AtivoForm
        ativoEmEdicao={null}
        submitting={false}
        error="Falha ao salvar ativo."
        fieldErrors={{
          Ticker: ['Ticker é obrigatório.'],
          PrecoAtual: ['Preço deve ser positivo.'],
          Quantidade: ['A quantidade deve ser maior ou igual a 0,0001.'],
        }}
        onSubmit={vi.fn().mockResolvedValue(false)}
        onCancelEdit={vi.fn()}
      />
    );

    expect(screen.getByRole('alert')).toHaveTextContent('Falha ao salvar ativo.');
    expect(screen.getByText('Ticker é obrigatório.')).toBeInTheDocument();
    expect(screen.getByText('Preço deve ser positivo.')).toBeInTheDocument();
    expect(
      screen.getByText('A quantidade deve ser maior ou igual a 0,0001.')
    ).toBeInTheDocument();
  });

  it('busca cotação com estado de loading, preenche preço e limpa status ao alterar ticker', async () => {
    let resolveQuote!: (quote: QuoteResponse) => void;
    const onBuscarCotacao = vi.fn(
      () =>
        new Promise<QuoteResponse>((resolve) => {
          resolveQuote = resolve;
        })
    );

    render(
      <AtivoForm
        ativoEmEdicao={null}
        submitting={false}
        error={null}
        onSubmit={vi.fn().mockResolvedValue(true)}
        onCancelEdit={vi.fn()}
        onBuscarCotacao={onBuscarCotacao}
      />
    );

    const buscarButton = screen.getByRole('button', { name: 'Buscar cotação' });
    expect(buscarButton).toBeDisabled();

    const tickerInput = screen.getByLabelText('Ticker');
    fireEvent.change(tickerInput, { target: { value: 'petr4' } });
    expect(buscarButton).toBeEnabled();

    fireEvent.click(buscarButton);

    expect(onBuscarCotacao).toHaveBeenCalledWith('PETR4');
    expect(screen.getByRole('button', { name: 'Buscando...' })).toBeDisabled();

    resolveQuote({
      ticker: 'PETR4',
      price: 38.5,
      currency: 'BRL',
      source: 'YahooFinance',
      updatedAtUtc: '2026-12-24T21:50:00Z',
    });

    await waitFor(() => {
      expect(screen.getByLabelText('Preço Atual (R$)')).toHaveValue(38.5);
    });
    expect(screen.getByRole('status')).toHaveTextContent('Cotação obtida para PETR4: R$ 38,50.');

    fireEvent.change(tickerInput, { target: { value: 'VALE3' } });
    expect(screen.queryByRole('status')).not.toBeInTheDocument();
  });

  it('exibe aviso inline em 404 ou 503 ao buscar cotação sem limpar o formulário', async () => {
    const onBuscarCotacao = vi
      .fn()
      .mockRejectedValueOnce(new ApiError(404, 'Cotação não encontrada.'))
      .mockRejectedValueOnce(
        new ApiError(503, 'O serviço de cotações está indisponível no momento.')
      );

    render(
      <AtivoForm
        ativoEmEdicao={null}
        submitting={false}
        error={null}
        onSubmit={vi.fn().mockResolvedValue(true)}
        onCancelEdit={vi.fn()}
        onBuscarCotacao={onBuscarCotacao}
      />
    );

    fireEvent.change(screen.getByLabelText('Ticker'), { target: { value: 'INVALIDO99' } });
    fireEvent.change(screen.getByLabelText('Nome'), { target: { value: 'Ativo Teste' } });
    fireEvent.change(screen.getByLabelText('Quantidade'), { target: { value: '10' } });

    fireEvent.click(screen.getByRole('button', { name: 'Buscar cotação' }));

    await waitFor(() => {
      expect(screen.getByRole('status')).toHaveTextContent(
        "Cotação não encontrada para 'INVALIDO99'. Informe o preço manualmente."
      );
    });
    expect(screen.getByLabelText('Nome')).toHaveValue('Ativo Teste');
    expect(screen.getByLabelText('Quantidade')).toHaveValue(10);

    fireEvent.click(screen.getByRole('button', { name: 'Buscar cotação' }));

    await waitFor(() => {
      expect(screen.getByRole('status')).toHaveTextContent(
        'O serviço de cotações está indisponível no momento.'
      );
    });
    expect(screen.getByLabelText('Nome')).toHaveValue('Ativo Teste');
  });

  it('envia precoAtual null quando campo preço fica em branco no cadastro e mantém campos se falhar', async () => {
    const onSubmit = vi.fn().mockResolvedValue(false);

    render(
      <AtivoForm
        ativoEmEdicao={null}
        submitting={false}
        error="Não foi possível obter a cotação automática."
        onSubmit={onSubmit}
        onCancelEdit={vi.fn()}
        onBuscarCotacao={vi.fn()}
      />
    );

    fireEvent.change(screen.getByLabelText('Ticker'), { target: { value: 'petr4' } });
    fireEvent.change(screen.getByLabelText('Nome'), { target: { value: 'Petrobras PN' } });
    fireEvent.change(screen.getByLabelText('Tipo'), { target: { value: 'Acao' } });
    fireEvent.change(screen.getByLabelText('Quantidade'), { target: { value: '100' } });

    fireEvent.click(screen.getByRole('button', { name: 'Cadastrar ativo' }));

    await waitFor(() => {
      expect(onSubmit).toHaveBeenCalledWith({
        ticker: 'PETR4',
        nome: 'Petrobras PN',
        tipo: 'Acao',
        precoAtual: null,
        quantidade: 100,
      });
    });

    expect(screen.getByLabelText('Ticker')).toHaveValue('PETR4');
    expect(screen.getByLabelText('Nome')).toHaveValue('Petrobras PN');
    expect(screen.getByLabelText('Quantidade')).toHaveValue(100);
  });

  it('oculta botão Buscar cotação no modo edição', () => {
    render(
      <AtivoForm
        ativoEmEdicao={{
          id: 7,
          ticker: 'HGLG11',
          nome: 'CSHG Logística',
          tipo: 'FII',
          precoAtual: 160.25,
          quantidade: 15,
        }}
        submitting={false}
        error={null}
        onSubmit={vi.fn().mockResolvedValue(true)}
        onCancelEdit={vi.fn()}
        onBuscarCotacao={vi.fn()}
      />
    );

    expect(screen.queryByRole('button', { name: 'Buscar cotação' })).not.toBeInTheDocument();
  });

  it('exibe detalhamento de conversão cambial ao buscar cotação de ativo internacional', async () => {
    const onBuscarCotacao = vi.fn().mockResolvedValue({
      ticker: 'NVDA',
      price: 1044.0,
      currency: 'BRL',
      source: 'YahooFinance',
      updatedAtUtc: '2026-12-24T23:00:00Z',
      originalPrice: 180.0,
      originalCurrency: 'USD',
      exchangeRate: 5.8,
    } satisfies QuoteResponse);

    render(
      <AtivoForm
        ativoEmEdicao={null}
        submitting={false}
        error={null}
        onSubmit={vi.fn().mockResolvedValue(true)}
        onCancelEdit={vi.fn()}
        onBuscarCotacao={onBuscarCotacao}
      />
    );

    fireEvent.change(screen.getByLabelText('Ticker'), { target: { value: 'nvda' } });
    fireEvent.click(screen.getByRole('button', { name: 'Buscar cotação' }));

    await waitFor(() => {
      expect(screen.getByLabelText('Preço Atual (R$)')).toHaveValue(1044);
    });

    const status = screen.getByRole('status');
    expect(status).toHaveTextContent('Cotação obtida para NVDA:');
    expect(status).toHaveTextContent(/R\$\s*1\.044,00/);
    expect(status).toHaveTextContent(/US\$\s*180,00/);
    expect(status).toHaveTextContent('5,8000');
  });

  it('usa fallback seguro de formatação quando moeda original não é reconhecida pelo Intl', async () => {
    const onBuscarCotacao = vi.fn().mockResolvedValue({
      ticker: 'TEST',
      price: 500.0,
      currency: 'BRL',
      source: 'YahooFinance',
      updatedAtUtc: '2026-12-24T23:00:00Z',
      originalPrice: 100.0,
      originalCurrency: 'INVALID_CUR',
      exchangeRate: 5.0,
    } satisfies QuoteResponse);

    render(
      <AtivoForm
        ativoEmEdicao={null}
        submitting={false}
        error={null}
        onSubmit={vi.fn().mockResolvedValue(true)}
        onCancelEdit={vi.fn()}
        onBuscarCotacao={onBuscarCotacao}
      />
    );

    fireEvent.change(screen.getByLabelText('Ticker'), { target: { value: 'TEST' } });
    fireEvent.click(screen.getByRole('button', { name: 'Buscar cotação' }));

    await waitFor(() => {
      expect(screen.getByLabelText('Preço Atual (R$)')).toHaveValue(500);
    });

    const status = screen.getByRole('status');
    expect(status).toHaveTextContent(/R\$\s*500,00/);
    expect(status).toHaveTextContent('INVALID_CUR 100.00');
    expect(status).toHaveTextContent('5,0000');
  });
});
