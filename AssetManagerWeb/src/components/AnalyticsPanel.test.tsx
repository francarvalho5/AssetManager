import { fireEvent, render, screen } from '@testing-library/react';
import { describe, expect, it, vi } from 'vitest';
import { AnalyticsPanel } from './AnalyticsPanel';
import type { PortfolioAnalytics } from '../types/ativo';

const analyticsMock: PortfolioAnalytics = {
  valorTotal: 5450,
  totalAtivos: 2,
  posicoes: [
    {
      ticker: 'PETR4',
      nome: 'Petrobras PN',
      tipo: 'Acao',
      precoAtual: 38.5,
      quantidade: 100,
      valorPosicao: 3850,
      percentualCarteira: 70.64,
    },
    {
      ticker: 'HGLG11',
      nome: 'CSHG Logística',
      tipo: 'FII',
      precoAtual: 160,
      quantidade: 10,
      valorPosicao: 1600,
      percentualCarteira: 29.36,
    },
  ],
  alocacaoPorTipo: [
    {
      tipo: 'Acao',
      valorTotal: 3850,
      percentual: 70.64,
      quantidadeAtivos: 1,
    },
    {
      tipo: 'FII',
      valorTotal: 1600,
      percentual: 29.36,
      quantidadeAtivos: 1,
    },
  ],
  concentracao: {
    maiorPosicao: {
      ticker: 'PETR4',
      percentualCarteira: 70.64,
    },
    indiceHhi: 5852.2,
    nivel: 'Alta',
  },
};

describe('components/AnalyticsPanel', () => {
  it('renderiza cards de resumo e barras de alocação por tipo', () => {
    render(
      <AnalyticsPanel
        analytics={analyticsMock}
        loading={false}
        error={null}
        onRetry={vi.fn()}
      />
    );

    expect(screen.getByText('Patrimônio Total')).toBeInTheDocument();
    expect(screen.getByText(/5\.450,00/)).toBeInTheDocument();
    expect(screen.getByText('2')).toBeInTheDocument();
    expect(screen.getByText('PETR4 (70,64%)')).toBeInTheDocument();
    expect(screen.getByText('5.852,20')).toBeInTheDocument();
    expect(screen.getByText('Alta')).toBeInTheDocument();

    const bars = screen.getAllByRole('progressbar');
    expect(bars).toHaveLength(2);
    expect(bars[0]).toHaveAttribute('aria-label', 'Alocação em Acao');
    expect(bars[1]).toHaveAttribute('aria-label', 'Alocação em FII');
  });

  it('renderiza carteira vazia com estado N/A e mensagem orientativa', () => {
    render(
      <AnalyticsPanel
        analytics={{
          valorTotal: 0,
          totalAtivos: 0,
          posicoes: [],
          alocacaoPorTipo: [],
          concentracao: {
            maiorPosicao: null,
            indiceHhi: 0,
            nivel: 'N/A',
          },
        }}
        loading={false}
        error={null}
        onRetry={vi.fn()}
      />
    );

    expect(screen.getByText('N/A')).toBeInTheDocument();
    expect(screen.getByText('—')).toBeInTheDocument();
    expect(
      screen.getByText('Cadastre ativos na carteira para visualizar a distribuição por tipo.')
    ).toBeInTheDocument();
  });

  it('exibe aviso amigável e botão Tentar novamente quando serviço retorna 503', () => {
    const onRetry = vi.fn();

    render(
      <AnalyticsPanel
        analytics={null}
        loading={false}
        error="O serviço de analytics está indisponível no momento."
        onRetry={onRetry}
      />
    );

    expect(screen.getByRole('alert')).toHaveTextContent(
      'Serviço de analytics indisponível no momento: O serviço de analytics está indisponível no momento.'
    );

    fireEvent.click(screen.getByRole('button', { name: 'Tentar novamente' }));
    expect(onRetry).toHaveBeenCalledTimes(1);
  });
});
