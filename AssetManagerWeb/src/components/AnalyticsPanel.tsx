import type { NivelConcentracao, PortfolioAnalytics } from '../types/ativo';

interface AnalyticsPanelProps {
  analytics: PortfolioAnalytics | null;
  loading: boolean;
  error: string | null;
  onRetry: () => void;
}

const currencyFormatter = new Intl.NumberFormat('pt-BR', {
  style: 'currency',
  currency: 'BRL',
});

const percentFormatter = new Intl.NumberFormat('pt-BR', {
  minimumFractionDigits: 2,
  maximumFractionDigits: 2,
});

function getNivelClassName(nivel: NivelConcentracao): string {
  switch (nivel) {
    case 'Baixa':
      return 'hhi-badge hhi-baixa';
    case 'Moderada':
      return 'hhi-badge hhi-moderada';
    case 'Alta':
      return 'hhi-badge hhi-alta';
    default:
      return 'hhi-badge hhi-na';
  }
}

export function AnalyticsPanel({ analytics, loading, error, onRetry }: AnalyticsPanelProps) {
  return (
    <section className="card analytics-card" aria-label="Resumo analítico da carteira">
      <div className="section-header">
        <div>
          <h2>Analytics da Carteira</h2>
          <p className="section-subtitle">
            Patrimônio total, alocação por tipo e concentração calculados via Pandas.
          </p>
        </div>
      </div>

      {error ? (
        <div className="status-box status-warning" role="alert">
          <span>Serviço de analytics indisponível no momento: {error}</span>
          <button
            type="button"
            className="btn btn-secondary btn-sm"
            onClick={onRetry}
            disabled={loading}
          >
            {loading ? 'Tentando...' : 'Tentar novamente'}
          </button>
        </div>
      ) : loading && !analytics ? (
        <div className="status-box status-loading" role="status">
          Calculando métricas da carteira...
        </div>
      ) : analytics ? (
        <>
          <div className="analytics-grid">
            <div className="metric-card">
              <span className="metric-label">Patrimônio Total</span>
              <strong className="metric-value">
                {currencyFormatter.format(analytics.valorTotal)}
              </strong>
            </div>

            <div className="metric-card">
              <span className="metric-label">Total de Ativos</span>
              <strong className="metric-value">{analytics.totalAtivos}</strong>
            </div>

            <div className="metric-card">
              <span className="metric-label">Maior Posição</span>
              <strong className="metric-value">
                {analytics.concentracao.maiorPosicao
                  ? `${analytics.concentracao.maiorPosicao.ticker} (${percentFormatter.format(analytics.concentracao.maiorPosicao.percentualCarteira)}%)`
                  : '—'}
              </strong>
            </div>

            <div className="metric-card">
              <span className="metric-label">Concentração (HHI)</span>
              <div className="metric-hhi-row">
                <strong className="metric-value">
                  {percentFormatter.format(analytics.concentracao.indiceHhi)}
                </strong>
                <span className={getNivelClassName(analytics.concentracao.nivel)}>
                  {analytics.concentracao.nivel}
                </span>
              </div>
            </div>
          </div>

          <div className="allocation-section">
            <h3>Alocação por Tipo</h3>
            {analytics.alocacaoPorTipo.length === 0 ? (
              <p className="allocation-empty">
                Cadastre ativos na carteira para visualizar a distribuição por tipo.
              </p>
            ) : (
              <div className="allocation-list">
                {analytics.alocacaoPorTipo.map((item) => {
                  const widthPercent = Math.min(100, Math.max(0, item.percentual));
                  return (
                    <div key={item.tipo} className="allocation-item">
                      <div className="allocation-meta">
                        <span className="allocation-type">
                          <span className="badge">{item.tipo}</span>
                          <span className="allocation-count">
                            {item.quantidadeAtivos}{' '}
                            {item.quantidadeAtivos === 1 ? 'ativo' : 'ativos'}
                          </span>
                        </span>
                        <span className="allocation-values">
                          {currencyFormatter.format(item.valorTotal)} (
                          {percentFormatter.format(item.percentual)}%)
                        </span>
                      </div>
                      <div
                        className="allocation-bar-track"
                        role="progressbar"
                        aria-label={`Alocação em ${item.tipo}`}
                        aria-valuenow={item.percentual}
                        aria-valuemin={0}
                        aria-valuemax={100}
                      >
                        <div
                          className="allocation-bar-fill"
                          style={{ width: `${widthPercent}%` }}
                        />
                      </div>
                    </div>
                  );
                })}
              </div>
            )}
          </div>
        </>
      ) : null}
    </section>
  );
}
