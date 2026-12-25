import { useCallback, useEffect, useState, type FormEvent } from 'react';
import './App.css';
import { AnalyticsPanel } from './components/AnalyticsPanel';
import { AtivoForm } from './components/AtivoForm';
import {
  ApiError,
  atualizarAtivo,
  atualizarCotacoes,
  buscarCotacao,
  criarAtivo,
  listarAtivos,
  login,
  obterAnalytics,
  removerAtivo,
} from './services/api';
import type {
  Ativo,
  AtivoRequest,
  CriarAtivoRequest,
  PortfolioAnalytics,
  QuoteResponse,
} from './types/ativo';

const TOKEN_STORAGE_KEY = 'assetmanager_jwt_token';
const THEME_STORAGE_KEY = 'assetmanager_theme';

type Theme = 'light' | 'dark';

function getInitialTheme(): Theme {
  const saved = localStorage.getItem(THEME_STORAGE_KEY);
  if (saved === 'light' || saved === 'dark') {
    return saved;
  }
  return window.matchMedia('(prefers-color-scheme: dark)').matches ? 'dark' : 'light';
}

const currencyFormatter = new Intl.NumberFormat('pt-BR', {
  style: 'currency',
  currency: 'BRL',
});

const quantityFormatter = new Intl.NumberFormat('pt-BR', {
  minimumFractionDigits: 0,
  maximumFractionDigits: 4,
});

export function App() {
  const [theme, setTheme] = useState<Theme>(getInitialTheme);
  const [token, setToken] = useState<string>(() => localStorage.getItem(TOKEN_STORAGE_KEY) ?? '');
  const [ativos, setAtivos] = useState<Ativo[]>([]);
  const [loading, setLoading] = useState(() => Boolean(localStorage.getItem(TOKEN_STORAGE_KEY)));
  const [error, setError] = useState<string | null>(null);
  const [tipoFiltro, setTipoFiltro] = useState('');

  const [username, setUsername] = useState('');
  const [password, setPassword] = useState('');
  const [loginLoading, setLoginLoading] = useState(false);
  const [loginError, setLoginError] = useState<string | null>(null);

  const [ativoEmEdicao, setAtivoEmEdicao] = useState<Ativo | null>(null);
  const [formSubmitting, setFormSubmitting] = useState(false);
  const [formError, setFormError] = useState<string | null>(null);
  const [formFieldErrors, setFormFieldErrors] = useState<Record<string, string[]> | undefined>(
    undefined
  );
  const [feedbackMessage, setFeedbackMessage] = useState<string | null>(null);
  const [deletingId, setDeletingId] = useState<number | null>(null);
  const [syncingQuotes, setSyncingQuotes] = useState(false);

  const [analytics, setAnalytics] = useState<PortfolioAnalytics | null>(null);
  const [analyticsLoading, setAnalyticsLoading] = useState(() =>
    Boolean(localStorage.getItem(TOKEN_STORAGE_KEY))
  );
  const [analyticsError, setAnalyticsError] = useState<string | null>(null);

  const encerrarSessaoPorExpiracao = useCallback(() => {
    localStorage.removeItem(TOKEN_STORAGE_KEY);
    setToken('');
    setAtivos([]);
    setAnalytics(null);
    setAnalyticsError(null);
    setAtivoEmEdicao(null);
    setFormError(null);
    setFormFieldErrors(undefined);
    setFeedbackMessage(null);
    setLoginError('Sessão expirada ou inválida. Faça login novamente.');
  }, []);

  const handleAuthOrError = useCallback(
    (err: unknown) => {
      if (err instanceof ApiError && err.status === 401) {
        encerrarSessaoPorExpiracao();
        return;
      }

      const message =
        err instanceof Error
          ? err.message
          : 'Não foi possível carregar os ativos. Verifique se a API está em execução.';
      setError(message);
    },
    [encerrarSessaoPorExpiracao]
  );

  const carregarAtivos = useCallback(
    async (authToken: string, filtro?: string) => {
      setLoading(true);
      setError(null);

      try {
        const dados = await listarAtivos(authToken, filtro);
        setAtivos(dados);
      } catch (err) {
        handleAuthOrError(err);
      } finally {
        setLoading(false);
      }
    },
    [handleAuthOrError]
  );

  const carregarAnalytics = useCallback(
    async (authToken: string) => {
      setAnalyticsLoading(true);
      setAnalyticsError(null);

      try {
        const resumo = await obterAnalytics(authToken);
        setAnalytics(resumo);
      } catch (err) {
        if (err instanceof ApiError && err.status === 401) {
          encerrarSessaoPorExpiracao();
          return;
        }
        setAnalyticsError(
          err instanceof Error
            ? err.message
            : 'Não foi possível carregar os dados analíticos da carteira.'
        );
      } finally {
        setAnalyticsLoading(false);
      }
    },
    [encerrarSessaoPorExpiracao]
  );

  useEffect(() => {
    document.documentElement.dataset.theme = theme;
    localStorage.setItem(THEME_STORAGE_KEY, theme);
  }, [theme]);

  useEffect(() => {
    if (!token) return;
    let cancelled = false;

    listarAtivos(token)
      .then((dados) => {
        if (!cancelled) {
          setAtivos(dados);
          setError(null);
        }
      })
      .catch((err) => {
        if (!cancelled) {
          handleAuthOrError(err);
        }
      })
      .finally(() => {
        if (!cancelled) {
          setLoading(false);
        }
      });

    obterAnalytics(token)
      .then((resumo) => {
        if (!cancelled) {
          setAnalytics(resumo);
          setAnalyticsError(null);
        }
      })
      .catch((err) => {
        if (!cancelled) {
          if (err instanceof ApiError && err.status === 401) {
            encerrarSessaoPorExpiracao();
            return;
          }
          setAnalyticsError(
            err instanceof Error
              ? err.message
              : 'Não foi possível carregar os dados analíticos da carteira.'
          );
        }
      })
      .finally(() => {
        if (!cancelled) {
          setAnalyticsLoading(false);
        }
      });

    return () => {
      cancelled = true;
    };
  }, [token, handleAuthOrError, encerrarSessaoPorExpiracao]);

  async function handleLogin(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    setLoginLoading(true);
    setLoginError(null);

    try {
      const response = await login({ username, password });
      localStorage.setItem(TOKEN_STORAGE_KEY, response.token);
      setLoading(true);
      setAnalyticsLoading(true);
      setToken(response.token);
      setPassword('');
    } catch (err) {
      setLoginError(err instanceof Error ? err.message : 'Falha ao autenticar.');
    } finally {
      setLoginLoading(false);
    }
  }

  function handleLogout() {
    localStorage.removeItem(TOKEN_STORAGE_KEY);
    setToken('');
    setAtivos([]);
    setAnalytics(null);
    setAnalyticsError(null);
    setAtivoEmEdicao(null);
    setError(null);
    setFormError(null);
    setFormFieldErrors(undefined);
    setFeedbackMessage(null);
  }

  function handleFiltrar(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (token) {
      void carregarAtivos(token, tipoFiltro);
    }
  }

  function handleLimparFiltro() {
    setTipoFiltro('');
    if (token) {
      void carregarAtivos(token, '');
    }
  }

  async function handleBuscarCotacao(ticker: string): Promise<QuoteResponse | null> {
    if (!token) return null;

    try {
      return await buscarCotacao(token, ticker);
    } catch (err) {
      if (err instanceof ApiError && err.status === 401) {
        encerrarSessaoPorExpiracao();
        return null;
      }
      throw err;
    }
  }

  async function handleSalvarAtivo(payload: CriarAtivoRequest): Promise<boolean> {
    if (!token) return false;

    setFormSubmitting(true);
    setFormError(null);
    setFormFieldErrors(undefined);
    setFeedbackMessage(null);

    try {
      if (ativoEmEdicao) {
        const editPayload: AtivoRequest = {
          ticker: payload.ticker,
          nome: payload.nome,
          tipo: payload.tipo,
          precoAtual: payload.precoAtual ?? 0,
          quantidade: payload.quantidade,
        };
        await atualizarAtivo(token, ativoEmEdicao.id, editPayload);

        setAtivos((listaAtual) => {
          const atualizada = listaAtual.map((item) =>
            item.id === ativoEmEdicao.id ? { ...item, ...editPayload } : item
          );
          if (tipoFiltro.trim() !== '') {
            return atualizada.filter(
              (item) => item.tipo.toLowerCase() === tipoFiltro.trim().toLowerCase()
            );
          }
          return atualizada;
        });

        setAtivoEmEdicao(null);
        setFeedbackMessage(`Ativo ${editPayload.ticker} atualizado com sucesso.`);
      } else {
        const criado = await criarAtivo(token, payload);

        const filtroAtivo = tipoFiltro.trim().toLowerCase();
        if (filtroAtivo === '' || criado.tipo.toLowerCase() === filtroAtivo) {
          setAtivos((listaAtual) => [...listaAtual, criado]);
        }

        setFeedbackMessage(`Ativo ${criado.ticker} cadastrado com sucesso.`);
      }

      void carregarAnalytics(token);
      return true;
    } catch (err) {
      if (err instanceof ApiError) {
        if (err.status === 401) {
          encerrarSessaoPorExpiracao();
          return false;
        }
        setFormError(err.message);
        setFormFieldErrors(err.fieldErrors);
      } else {
        setFormError(err instanceof Error ? err.message : 'Erro ao salvar ativo.');
      }
      return false;
    } finally {
      setFormSubmitting(false);
    }
  }

  function handleIniciarEdicao(ativo: Ativo) {
    setAtivoEmEdicao(ativo);
    setFormError(null);
    setFormFieldErrors(undefined);
    setFeedbackMessage(null);
  }

  function handleCancelarEdicao() {
    setAtivoEmEdicao(null);
    setFormError(null);
    setFormFieldErrors(undefined);
  }

  async function handleExcluirAtivo(ativo: Ativo) {
    if (!token) return;

    const confirmado = window.confirm(
      `Deseja realmente excluir o ativo ${ativo.ticker} (${ativo.nome})?`
    );
    if (!confirmado) return;

    setDeletingId(ativo.id);
    setError(null);
    setFeedbackMessage(null);

    try {
      await removerAtivo(token, ativo.id);
      setAtivos((listaAtual) => listaAtual.filter((item) => item.id !== ativo.id));

      if (ativoEmEdicao?.id === ativo.id) {
        setAtivoEmEdicao(null);
        setFormError(null);
        setFormFieldErrors(undefined);
      }

      setFeedbackMessage(`Ativo ${ativo.ticker} excluído com sucesso.`);
      void carregarAnalytics(token);
    } catch (err) {
      handleAuthOrError(err);
    } finally {
      setDeletingId(null);
    }
  }

  async function handleAtualizarCotacoes() {
    if (!token) return;

    setSyncingQuotes(true);
    setError(null);
    setFeedbackMessage(null);

    try {
      const resultado = await atualizarCotacoes(token);
      await carregarAtivos(token, tipoFiltro);
      void carregarAnalytics(token);

      if (resultado.totalAtivos === 0) {
        setFeedbackMessage('Nenhum ativo cadastrado para atualizar cotações.');
      } else if (resultado.naoEncontrados.length > 0) {
        setFeedbackMessage(
          `Cotações atualizadas: ${resultado.atualizados} de ${resultado.totalAtivos}. Não encontrados: ${resultado.naoEncontrados.join(', ')}.`
        );
      } else {
        setFeedbackMessage(
          `Cotações reais atualizadas com sucesso (${resultado.atualizados} de ${resultado.totalAtivos} ativo(s)).`
        );
      }
    } catch (err) {
      handleAuthOrError(err);
    } finally {
      setSyncingQuotes(false);
    }
  }

  return (
    <div className="app-shell">
      <header className="app-header">
        <div>
          <h1>AssetManager</h1>
          <p className="subtitle">Carteira de Ativos Financeiros</p>
        </div>
        <div className="header-actions">
          <button
            type="button"
            className="btn btn-secondary"
            onClick={() => setTheme((prev) => (prev === 'dark' ? 'light' : 'dark'))}
          >
            {theme === 'dark' ? (
              <>
                <svg
                  width="16"
                  height="16"
                  viewBox="0 0 24 24"
                  fill="none"
                  stroke="currentColor"
                  strokeWidth="2"
                  strokeLinecap="round"
                  strokeLinejoin="round"
                  aria-hidden="true"
                >
                  <circle cx="12" cy="12" r="4" />
                  <path d="M12 2v2" />
                  <path d="M12 20v2" />
                  <path d="m4.93 4.93 1.41 1.41" />
                  <path d="m17.66 17.66 1.41 1.41" />
                  <path d="M2 12h2" />
                  <path d="M20 12h2" />
                  <path d="m6.34 17.66-1.41 1.41" />
                  <path d="m19.07 4.93-1.41 1.41" />
                </svg>
                <span>Modo claro</span>
              </>
            ) : (
              <>
                <svg
                  width="16"
                  height="16"
                  viewBox="0 0 24 24"
                  fill="none"
                  stroke="currentColor"
                  strokeWidth="2"
                  strokeLinecap="round"
                  strokeLinejoin="round"
                  aria-hidden="true"
                >
                  <path d="M12 3a6 6 0 0 0 9 9 9 9 0 1 1-9-9Z" />
                </svg>
                <span>Modo escuro</span>
              </>
            )}
          </button>
          {token && (
            <button type="button" className="btn btn-secondary" onClick={handleLogout}>
              Sair
            </button>
          )}
        </div>
      </header>

      {!token ? (
        <section className="card login-card">
          <h2>Entrar na API</h2>
          <p className="login-hint">
            As rotas de <code>/api/ativos</code> exigem autenticação JWT. Informe as credenciais
            configuradas na <code>AssetManagerApi</code>.
          </p>

          {loginError && (
            <div className="status-box status-error" role="alert">
              <span>{loginError}</span>
            </div>
          )}

          <form onSubmit={handleLogin}>
            <div className="form-group">
              <label htmlFor="username">Usuário</label>
              <input
                id="username"
                type="text"
                value={username}
                onChange={(e) => setUsername(e.target.value)}
                placeholder="Ex.: admin"
                required
                autoComplete="username"
              />
            </div>

            <div className="form-group">
              <label htmlFor="password">Senha</label>
              <input
                id="password"
                type="password"
                value={password}
                onChange={(e) => setPassword(e.target.value)}
                placeholder="Sua senha"
                required
                autoComplete="current-password"
              />
            </div>

            <button type="submit" className="btn btn-primary" disabled={loginLoading}>
              {loginLoading ? 'Autenticando...' : 'Entrar'}
            </button>
          </form>
        </section>
      ) : (
        <div className="dashboard-stack">
          <AtivoForm
            key={ativoEmEdicao?.id ?? 'novo'}
            ativoEmEdicao={ativoEmEdicao}
            submitting={formSubmitting}
            error={formError}
            fieldErrors={formFieldErrors}
            onSubmit={handleSalvarAtivo}
            onCancelEdit={handleCancelarEdicao}
            onBuscarCotacao={handleBuscarCotacao}
          />

          <AnalyticsPanel
            analytics={analytics}
            loading={analyticsLoading}
            error={analyticsError}
            onRetry={() => void carregarAnalytics(token)}
          />

          <main className="card">
            {feedbackMessage && (
              <div className="status-box status-success" role="status">
                <span>{feedbackMessage}</span>
                <button
                  type="button"
                  className="btn-dismiss"
                  onClick={() => setFeedbackMessage(null)}
                  aria-label="Fechar aviso"
                >
                  ×
                </button>
              </div>
            )}

            <div className="toolbar">
              <form className="filter-form" onSubmit={handleFiltrar}>
                <input
                  type="text"
                  value={tipoFiltro}
                  onChange={(e) => setTipoFiltro(e.target.value)}
                  placeholder="Filtrar por tipo (ex.: Acao, FII)"
                  aria-label="Filtrar por tipo"
                />
                <button type="submit" className="btn btn-secondary" disabled={loading}>
                  Filtrar
                </button>
                {tipoFiltro && (
                  <button
                    type="button"
                    className="btn btn-secondary"
                    onClick={handleLimparFiltro}
                    disabled={loading}
                  >
                    Limpar
                  </button>
                )}
              </form>

              <div className="toolbar-actions">
                <button
                  type="button"
                  className="btn btn-primary"
                  onClick={() => void handleAtualizarCotacoes()}
                  disabled={loading || syncingQuotes || ativos.length === 0}
                >
                  {syncingQuotes ? 'Buscando cotações...' : 'Atualizar cotações'}
                </button>
              </div>
            </div>

            {error && (
              <div className="status-box status-error" role="alert">
                <span>Erro ao carregar ativos: {error}</span>
                <button
                  type="button"
                  className="btn btn-secondary"
                  onClick={() => void carregarAtivos(token, tipoFiltro)}
                >
                  Tentar novamente
                </button>
              </div>
            )}

            {loading ? (
              <div className="status-box status-loading" role="status">
                Carregando ativos da API...
              </div>
            ) : ativos.length === 0 && !error ? (
              <div className="status-empty">
                Nenhum ativo encontrado{tipoFiltro ? ` para o tipo "${tipoFiltro}"` : ''}.
              </div>
            ) : (
              <div className="table-wrapper">
                <table className="ativos-table">
                  <thead>
                    <tr>
                      <th>Ticker</th>
                      <th>Nome</th>
                      <th>Tipo</th>
                      <th>Preço Atual</th>
                      <th>Quantidade</th>
                      <th>Valor Total</th>
                      <th className="actions-col">Ações</th>
                    </tr>
                  </thead>
                  <tbody>
                    {ativos.map((ativo) => (
                      <tr
                        key={ativo.id}
                        className={ativoEmEdicao?.id === ativo.id ? 'editing-row' : undefined}
                      >
                        <td className="ticker-cell">{ativo.ticker}</td>
                        <td>{ativo.nome}</td>
                        <td>
                          <span className="badge">{ativo.tipo}</span>
                        </td>
                        <td className="price-cell">
                          {currencyFormatter.format(ativo.precoAtual)}
                        </td>
                        <td className="price-cell">
                          {quantityFormatter.format(ativo.quantidade)}
                        </td>
                        <td className="price-cell">
                          {currencyFormatter.format(ativo.precoAtual * ativo.quantidade)}
                        </td>
                        <td className="actions-cell">
                          <button
                            type="button"
                            className="btn btn-secondary btn-sm"
                            onClick={() => handleIniciarEdicao(ativo)}
                            disabled={deletingId === ativo.id || formSubmitting}
                          >
                            Editar
                          </button>
                          <button
                            type="button"
                            className="btn btn-danger btn-sm"
                            onClick={() => void handleExcluirAtivo(ativo)}
                            disabled={deletingId === ativo.id || formSubmitting}
                          >
                            {deletingId === ativo.id ? 'Excluindo...' : 'Excluir'}
                          </button>
                        </td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            )}
          </main>
        </div>
      )}
    </div>
  );
}

export default App;
