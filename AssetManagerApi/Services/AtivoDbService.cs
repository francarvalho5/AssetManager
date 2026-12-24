using AssetManagerApi.Data;
using AssetManagerApi.DTOs;
using AssetManagerApi.Models;
using Microsoft.EntityFrameworkCore;

namespace AssetManagerApi.Services;

public class AtivoDbService : IAtivoService
{
    private readonly AppDbContext _context;

    public AtivoDbService(AppDbContext context)
    {
        _context = context;
    }

    public List<Ativo> ObterTodos(string? tipo = null)
    {
        var query = _context.Ativos.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(tipo))
        {
            var tipoNormalizado = tipo.Trim();
            query = query.Where(a => a.Tipo == tipoNormalizado);
        }

        return query.OrderBy(a => a.Id).ToList();
    }

    public Ativo? ObterPorId(int id)
    {
        return _context.Ativos.AsNoTracking().FirstOrDefault(a => a.Id == id);
    }

    public bool TickerExiste(string ticker, int? ignorarId = null)
    {
        var tickerNormalizado = ticker.Trim().ToUpperInvariant();
        return _context.Ativos.Any(a =>
            a.Id != ignorarId &&
            a.Ticker.ToUpper() == tickerNormalizado);
    }

    public Ativo Criar(AtivoRequestDto novoAtivo)
    {
        var ativo = new Ativo
        {
            Ticker = novoAtivo.Ticker.Trim().ToUpperInvariant(),
            Nome = novoAtivo.Nome.Trim(),
            Tipo = novoAtivo.Tipo.Trim(),
            PrecoAtual = novoAtivo.PrecoAtual,
            Quantidade = novoAtivo.Quantidade
        };

        _context.Ativos.Add(ativo);
        _context.SaveChanges();
        return ativo;
    }

    public bool Atualizar(int id, AtivoRequestDto ativoAtualizado)
    {
        var existente = _context.Ativos.FirstOrDefault(a => a.Id == id);
        if (existente is null)
        {
            return false;
        }

        existente.Ticker = ativoAtualizado.Ticker.Trim().ToUpperInvariant();
        existente.Nome = ativoAtualizado.Nome.Trim();
        existente.Tipo = ativoAtualizado.Tipo.Trim();
        existente.PrecoAtual = ativoAtualizado.PrecoAtual;
        existente.Quantidade = ativoAtualizado.Quantidade;

        _context.SaveChanges();
        return true;
    }

    public bool Remover(int id)
    {
        var existente = _context.Ativos.FirstOrDefault(a => a.Id == id);
        if (existente is null)
        {
            return false;
        }

        _context.Ativos.Remove(existente);
        _context.SaveChanges();
        return true;
    }
}
