import { useState, type FormEvent } from 'react';
import { ApiError } from '../services/api';
import type { Ativo, CriarAtivoRequest, QuoteResponse } from '../types/ativo';

interface AtivoFormProps {
  ativoEmEdicao: Ativo | null;
  submitting: boolean;
  error: string | null;
  fieldErrors?: Record<string, string[]>;
  onSubmit: (payload: CriarAtivoRequest) => Promise<boolean>;
  onCancelEdit: () => void;
  onBuscarCotacao?: (ticker: string) => Promise<QuoteResponse | null>;
}

interface QuoteFeedback {
  type: 'success' | 'warning';
  message: string;
}

function formatCurrency(value: number, currency: string): string {
  try {
    return new Intl.NumberFormat('pt-BR', {
      style: 'currency',
      currency,
    }).format(value);
  } catch {
    return `${currency} ${value.toFixed(2)}`;
  }
}

function getFieldError(fieldErrors: Record<string, string[]> | undefined, key: string): string | null {
  if (!fieldErrors) return null;
  const matchedKey = Object.keys(fieldErrors).find(
    (k) => k.toLowerCase() === key.toLowerCase()
  );
  if (!matchedKey) return null;
  const messages = fieldErrors[matchedKey];
  return messages && messages.length > 0 ? messages.join(' ') : null;
}

export function AtivoForm({
  ativoEmEdicao,
  submitting,
  error,
  fieldErrors,
  onSubmit,
  onCancelEdit,
  onBuscarCotacao,
}: AtivoFormProps) {
  const [ticker, setTicker] = useState(ativoEmEdicao?.ticker ?? '');
  const [nome, setNome] = useState(ativoEmEdicao?.nome ?? '');
  const [tipo, setTipo] = useState(ativoEmEdicao?.tipo ?? '');
  const [precoAtual, setPrecoAtual] = useState(
    ativoEmEdicao ? String(ativoEmEdicao.precoAtual) : ''
  );
  const [quantidade, setQuantidade] = useState(
    ativoEmEdicao ? String(ativoEmEdicao.quantidade) : ''
  );
  const [fetchingQuote, setFetchingQuote] = useState(false);
  const [quoteFeedback, setQuoteFeedback] = useState<QuoteFeedback | null>(null);

  const isEditing = ativoEmEdicao !== null;

  async function handleBuscarCotacaoClick() {
    if (!onBuscarCotacao || isEditing) return;

    const tickerNormalizado = ticker.trim().toUpperCase();
    if (!tickerNormalizado) return;

    setFetchingQuote(true);
    setQuoteFeedback(null);

    try {
      const cotacao = await onBuscarCotacao(tickerNormalizado);
      if (!cotacao) {
        return;
      }

      setPrecoAtual(cotacao.price.toFixed(2));
      const { originalCurrency, originalPrice, exchangeRate } = cotacao;
      const message =
        originalCurrency != null && originalPrice != null && exchangeRate != null
          ? `Cotação obtida para ${cotacao.ticker}: ${formatCurrency(cotacao.price, 'BRL')} (${formatCurrency(originalPrice, originalCurrency)} × ${exchangeRate.toFixed(4).replace('.', ',')}).`
          : `Cotação obtida para ${cotacao.ticker}: R$ ${cotacao.price.toFixed(2).replace('.', ',')}.`;
      setQuoteFeedback({
        type: 'success',
        message,
      });
    } catch (err) {
      if (err instanceof ApiError && err.status === 404) {
        setQuoteFeedback({
          type: 'warning',
          message: `Cotação não encontrada para '${tickerNormalizado}'. Informe o preço manualmente.`,
        });
      } else {
        const message =
          err instanceof Error && err.message.trim() !== ''
            ? err.message
            : 'Serviço de cotações indisponível no momento. Informe o preço manualmente.';
        setQuoteFeedback({
          type: 'warning',
          message,
        });
      }
    } finally {
      setFetchingQuote(false);
    }
  }

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();

    const precoTrimmed = precoAtual.trim();
    let precoPayload: number | null;
    if (!isEditing && precoTrimmed === '') {
      precoPayload = null;
    } else {
      const precoNumerico = Number(precoTrimmed.replace(',', '.'));
      precoPayload = Number.isFinite(precoNumerico) ? precoNumerico : 0;
    }

    const quantidadeNumerica = Number(quantidade.replace(',', '.'));
    const payload: CriarAtivoRequest = {
      ticker: ticker.trim().toUpperCase(),
      nome: nome.trim(),
      tipo: tipo.trim(),
      precoAtual: precoPayload,
      quantidade: Number.isFinite(quantidadeNumerica) ? quantidadeNumerica : 0,
    };

    const ok = await onSubmit(payload);
    if (ok && !isEditing) {
      setTicker('');
      setNome('');
      setTipo('');
      setPrecoAtual('');
      setQuantidade('');
      setQuoteFeedback(null);
    }
  }

  const tickerError = getFieldError(fieldErrors, 'ticker');
  const nomeError = getFieldError(fieldErrors, 'nome');
  const tipoError = getFieldError(fieldErrors, 'tipo');
  const precoError = getFieldError(fieldErrors, 'precoAtual');
  const quantidadeError = getFieldError(fieldErrors, 'quantidade');

  return (
    <section className="card form-card" aria-label={isEditing ? 'Editar ativo' : 'Cadastrar ativo'}>
      <div className="section-header">
        <div>
          <h2>{isEditing ? `Editar Ativo — ${ativoEmEdicao.ticker}` : 'Cadastrar Novo Ativo'}</h2>
          <p className="section-subtitle">
            {isEditing
              ? 'Altere os dados ou o preço atual e salve para atualizar na API.'
              : 'Preencha os campos abaixo para adicionar um novo ativo à carteira.'}
          </p>
        </div>
        {isEditing && (
          <button
            type="button"
            className="btn btn-secondary"
            onClick={onCancelEdit}
            disabled={submitting}
          >
            Cancelar edição
          </button>
        )}
      </div>

      {error && (
        <div className="status-box status-error" role="alert">
          <span>{error}</span>
        </div>
      )}

      <form className="ativo-form" onSubmit={handleSubmit} noValidate>
        <div className="form-grid">
          <div className="form-group">
            <label htmlFor="ativo-ticker">Ticker</label>
            <input
              id="ativo-ticker"
              type="text"
              value={ticker}
              onChange={(e) => {
                setTicker(e.target.value.toUpperCase());
                setQuoteFeedback(null);
              }}
              placeholder="Ex.: PETR4"
              disabled={submitting || fetchingQuote}
            />
            {tickerError && <span className="field-error">{tickerError}</span>}
          </div>

          <div className="form-group">
            <label htmlFor="ativo-nome">Nome</label>
            <input
              id="ativo-nome"
              type="text"
              value={nome}
              onChange={(e) => setNome(e.target.value)}
              placeholder="Ex.: Petrobras PN"
              disabled={submitting}
            />
            {nomeError && <span className="field-error">{nomeError}</span>}
          </div>

          <div className="form-group">
            <label htmlFor="ativo-tipo">Tipo</label>
            <input
              id="ativo-tipo"
              type="text"
              list="tipos-ativo"
              value={tipo}
              onChange={(e) => setTipo(e.target.value)}
              placeholder="Ex.: Acao, FII, ETF"
              disabled={submitting}
            />
            <datalist id="tipos-ativo">
              <option value="Acao" />
              <option value="FII" />
              <option value="ETF" />
              <option value="RendaFixa" />
              <option value="Cripto" />
            </datalist>
            {tipoError && <span className="field-error">{tipoError}</span>}
          </div>

          <div className="form-group">
            <label htmlFor="ativo-quantidade">Quantidade</label>
            <input
              id="ativo-quantidade"
              type="number"
              step="0.0001"
              min="0.0001"
              value={quantidade}
              onChange={(e) => setQuantidade(e.target.value)}
              placeholder="Ex.: 100"
              disabled={submitting}
            />
            {quantidadeError && <span className="field-error">{quantidadeError}</span>}
          </div>

          <div className="form-group form-group-price">
            <label htmlFor="ativo-preco">Preço Atual (R$)</label>
            <div className="price-input-row">
              <input
                id="ativo-preco"
                type="number"
                step="0.01"
                value={precoAtual}
                onChange={(e) => setPrecoAtual(e.target.value)}
                disabled={submitting || fetchingQuote}
              />
              {!isEditing && (
                <button
                  type="button"
                  className="btn btn-secondary btn-sm btn-quote"
                  onClick={() => void handleBuscarCotacaoClick()}
                  disabled={submitting || fetchingQuote || ticker.trim() === '' || !onBuscarCotacao}
                >
                  {fetchingQuote ? 'Buscando...' : 'Buscar cotação'}
                </button>
              )}
            </div>
            {!isEditing && quoteFeedback && (
              <span
                className={`quote-feedback quote-feedback-${quoteFeedback.type}`}
                role="status"
              >
                {quoteFeedback.message}
              </span>
            )}
            {precoError && <span className="field-error">{precoError}</span>}
          </div>
        </div>

        <div className="form-actions">
          <button type="submit" className="btn btn-primary" disabled={submitting || fetchingQuote}>
            {submitting
              ? isEditing
                ? 'Salvando...'
                : 'Cadastrando...'
              : isEditing
                ? 'Salvar alterações'
                : 'Cadastrar ativo'}
          </button>
        </div>
      </form>
    </section>
  );
}
