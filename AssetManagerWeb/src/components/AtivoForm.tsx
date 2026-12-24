import { useState, type FormEvent } from 'react';
import type { Ativo, AtivoRequest } from '../types/ativo';

interface AtivoFormProps {
  ativoEmEdicao: Ativo | null;
  submitting: boolean;
  error: string | null;
  fieldErrors?: Record<string, string[]>;
  onSubmit: (payload: AtivoRequest) => Promise<boolean>;
  onCancelEdit: () => void;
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

  const isEditing = ativoEmEdicao !== null;

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();

    const precoNumerico = Number(precoAtual.replace(',', '.'));
    const quantidadeNumerica = Number(quantidade.replace(',', '.'));
    const payload: AtivoRequest = {
      ticker: ticker.trim().toUpperCase(),
      nome: nome.trim(),
      tipo: tipo.trim(),
      precoAtual: Number.isFinite(precoNumerico) ? precoNumerico : 0,
      quantidade: Number.isFinite(quantidadeNumerica) ? quantidadeNumerica : 0,
    };

    const ok = await onSubmit(payload);
    if (ok && !isEditing) {
      setTicker('');
      setNome('');
      setTipo('');
      setPrecoAtual('');
      setQuantidade('');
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
              onChange={(e) => setTicker(e.target.value.toUpperCase())}
              placeholder="Ex.: PETR4"
              disabled={submitting}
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
            <label htmlFor="ativo-preco">Preço Atual (R$)</label>
            <input
              id="ativo-preco"
              type="number"
              step="0.01"
              value={precoAtual}
              onChange={(e) => setPrecoAtual(e.target.value)}
              placeholder="Ex.: 38.50"
              disabled={submitting}
            />
            {precoError && <span className="field-error">{precoError}</span>}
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
        </div>

        <div className="form-actions">
          <button type="submit" className="btn btn-primary" disabled={submitting}>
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
