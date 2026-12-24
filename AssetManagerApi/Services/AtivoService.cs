using AssetManagerApi.DTOs;
using AssetManagerApi.Models;

namespace AssetManagerApi.Services;

public class AtivoService : IAtivoService
{
    private readonly List<Ativo> _ativos =
    [
        new Ativo { Id = 1, Ticker = "PETR4", Nome = "Petrobras PN", Tipo = "Ação", PrecoAtual = 38.50m, Quantidade = 100m },
        new Ativo { Id = 2, Ticker = "VALE3", Nome = "Vale ON", Tipo = "Ação", PrecoAtual = 62.10m, Quantidade = 50m },
        new Ativo { Id = 3, Ticker = "CDB-LIQ", Nome = "CDB Liquidez Diária", Tipo = "Renda Fixa", PrecoAtual = 1000.00m, Quantidade = 1m }
    ];

    private int _proximoId = 4;

    public List<Ativo> ObterTodos(string? tipo = null)
    {
        if (string.IsNullOrWhiteSpace(tipo))
        {
            return _ativos;
        }

        return _ativos
            .Where(a => a.Tipo.Equals(tipo.Trim(), StringComparison.OrdinalIgnoreCase))
            .ToList();
    }

    public Ativo? ObterPorId(int id)
    {
        return _ativos.FirstOrDefault(a => a.Id == id);
    }

    public bool TickerExiste(string ticker, int? ignorarId = null)
    {
        var tickerNormalizado = ticker.Trim();
        return _ativos.Any(a =>
            a.Id != ignorarId &&
            a.Ticker.Equals(tickerNormalizado, StringComparison.OrdinalIgnoreCase));
    }

    public Ativo Criar(AtivoRequestDto novoAtivo)
    {
        var ativo = new Ativo
        {
            Id = _proximoId++,
            Ticker = novoAtivo.Ticker,
            Nome = novoAtivo.Nome,
            Tipo = novoAtivo.Tipo,
            PrecoAtual = novoAtivo.PrecoAtual,
            Quantidade = novoAtivo.Quantidade
        };

        _ativos.Add(ativo);
        return ativo;
    }

    public bool Atualizar(int id, AtivoRequestDto ativoAtualizado)
    {
        var existente = ObterPorId(id);
        if (existente is null)
        {
            return false;
        }

        existente.Ticker = ativoAtualizado.Ticker;
        existente.Nome = ativoAtualizado.Nome;
        existente.Tipo = ativoAtualizado.Tipo;
        existente.PrecoAtual = ativoAtualizado.PrecoAtual;
        existente.Quantidade = ativoAtualizado.Quantidade;
        return true;
    }

    public bool Remover(int id)
    {
        var existente = ObterPorId(id);
        if (existente is null)
        {
            return false;
        }

        _ativos.Remove(existente);
        return true;
    }
}
