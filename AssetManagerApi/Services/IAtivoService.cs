using AssetManagerApi.DTOs;
using AssetManagerApi.Models;

namespace AssetManagerApi.Services;

public interface IAtivoService
{
    List<Ativo> ObterTodos(string? tipo = null);
    Ativo? ObterPorId(int id);
    bool TickerExiste(string ticker, int? ignorarId = null);
    Ativo Criar(AtivoRequestDto novoAtivo);
    bool Atualizar(int id, AtivoRequestDto ativoAtualizado);
    bool Remover(int id);
}
