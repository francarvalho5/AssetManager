import { useCallback, useEffect, useState, type FormEvent } from 'react';
import './App.css';
import { AtivoForm } from './components/AtivoForm';
import {
  ApiError,
  atualizarAtivo,
  criarAtivo,
  listarAtivos,
  login,
  removerAtivo,
} from './services/api';
import type { Ativo, AtivoRequest } from './types/ativo';

const TOKEN_STORAGE_KEY = 'assetmanager_jwt_token';

const currencyFormatter = new Intl.NumberFormat('pt-BR', {
  style: 'currency',
  currency: 'BRL',
});

export function App() {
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

  const encerrarSessaoPorExpiracao = useCallback(() => {
    localStorage.removeItem(TOKEN_STORAGE_KEY);
    setToken('');
    setAtivos([]);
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

    return () => {
      cancelled = true;
    };
  }, [token, handleAuthOrError]);

  async function handleLogin(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    setLoginLoading(true);
    setLoginError(null);

    try {
      const response = await login({ username, password });
      localStorage.setItem(TOKEN_STORAGE_KEY, response.token);
      setLoading(true);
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

  async function handleSalvarAtivo(payload: AtivoRequest): Promise<boolean> {
    if (!token) return false;

    setFormSubmitting(true);
    setFormError(null);
    setFormFieldErrors(undefined);
    setFeedbackMessage(null);

    try {
      if (ativoEmEdicao) {
        await atualizarAtivo(token, ativoEmEdicao.id, payload);

        setAtivos((listaAtual) => {
          const atualizada = listaAtual.map((item) =>
            item.id === ativoEmEdicao.id ? { ...item, ...payload } : item
          );
          if (tipoFiltro.trim() !== '') {
            return atualizada.filter(
              (item) => item.tipo.toLowerCase() === tipoFiltro.trim().toLowerCase()
            );
          }
          return atualizada;
        });

        setAtivoEmEdicao(null);
        setFeedbackMessage(`Ativo ${payload.ticker} atualizado com sucesso.`);
      } else {
        const criado = await criarAtivo(token, payload);

        const filtroAtivo = tipoFiltro.trim().toLowerCase();
        if (filtroAtivo === '' || criado.tipo.toLowerCase() === filtroAtivo) {
          setAtivos((listaAtual) => [...listaAtual, criado]);
        }

        setFeedbackMessage(`Ativo ${criado.ticker} cadastrado com sucesso.`);
      }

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
    } catch (err) {
      handleAuthOrError(err);
    } finally {
      setDeletingId(null);
    }
  }

  return (
    <div className="app-shell">
      <header className="app-header">
        <div>
          <h1>AssetManager</h1>
          <p className="subtitle">Carteira de Ativos Financeiros</p>
        </div>
        {token && (
          <button type="button" className="btn btn-secondary" onClick={handleLogout}>
            Sair
          </button>
        )}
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

              <button
                type="button"
                className="btn btn-primary"
                onClick={() => void carregarAtivos(token, tipoFiltro)}
                disabled={loading}
              >
                {loading ? 'Atualizando...' : 'Atualizar'}
              </button>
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
