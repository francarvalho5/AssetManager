import { useCallback, useEffect, useState, type FormEvent } from 'react';
import './App.css';
import { ApiError, listarAtivos, login } from './services/api';
import type { Ativo } from './types/ativo';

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

  const handleAuthOrError = useCallback((err: unknown) => {
    if (err instanceof ApiError && err.status === 401) {
      localStorage.removeItem(TOKEN_STORAGE_KEY);
      setToken('');
      setAtivos([]);
      setLoginError('Sessão expirada ou inválida. Faça login novamente.');
      return;
    }

    const message =
      err instanceof Error
        ? err.message
        : 'Não foi possível carregar os ativos. Verifique se a API está em execução.';
    setError(message);
  }, []);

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
    setError(null);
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

  return (
    <div className="app-shell">
      <header className="app-header">
        <div>
          <h1>AssetManager</h1>
          <p className="subtitle">Carteira de Ativos Financeiros — Dia 5 (React + TypeScript)</p>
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
            A rota <code>GET /api/ativos</code> exige autenticação JWT. Informe as credenciais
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
        <main className="card">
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
                  </tr>
                </thead>
                <tbody>
                  {ativos.map((ativo) => (
                    <tr key={ativo.id}>
                      <td className="ticker-cell">{ativo.ticker}</td>
                      <td>{ativo.nome}</td>
                      <td>
                        <span className="badge">{ativo.tipo}</span>
                      </td>
                      <td className="price-cell">
                        {currencyFormatter.format(ativo.precoAtual)}
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          )}
        </main>
      )}
    </div>
  );
}

export default App;
