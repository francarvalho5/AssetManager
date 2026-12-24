import { fireEvent, render, screen, waitFor } from '@testing-library/react';
import { describe, expect, it, vi } from 'vitest';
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
});
