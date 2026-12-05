using AssetManagerApi.DTOs;
using AssetManagerApi.Models;
using AssetManagerApi.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AssetManagerApi.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class AtivosController : ControllerBase
{
    private readonly IAtivoService _ativoService;

    public AtivosController(IAtivoService ativoService)
    {
        _ativoService = ativoService;
    }

    [HttpGet]
    public ActionResult<List<Ativo>> ObterTodos([FromQuery] string? tipo)
    {
        return Ok(_ativoService.ObterTodos(tipo));
    }

    [HttpGet("{id:int}")]
    public ActionResult<Ativo> ObterPorId(int id)
    {
        var ativo = _ativoService.ObterPorId(id);
        if (ativo is null)
        {
            return NotFound(new { mensagem = $"Ativo com id {id} não encontrado." });
        }

        return Ok(ativo);
    }

    [HttpPost]
    public ActionResult<Ativo> Criar([FromBody] AtivoRequestDto novoAtivo)
    {
        var tickerNormalizado = novoAtivo.Ticker.Trim().ToUpperInvariant();
        if (_ativoService.TickerExiste(tickerNormalizado))
        {
            return Conflict(new { mensagem = $"Já existe um ativo cadastrado com o ticker '{tickerNormalizado}'." });
        }

        var criado = _ativoService.Criar(novoAtivo);
        return CreatedAtAction(nameof(ObterPorId), new { id = criado.Id }, criado);
    }

    [HttpPut("{id:int}")]
    public IActionResult Atualizar(int id, [FromBody] AtivoRequestDto ativoAtualizado)
    {
        var tickerNormalizado = ativoAtualizado.Ticker.Trim().ToUpperInvariant();
        if (_ativoService.TickerExiste(tickerNormalizado, ignorarId: id))
        {
            return Conflict(new { mensagem = $"Já existe outro ativo cadastrado com o ticker '{tickerNormalizado}'." });
        }

        var atualizado = _ativoService.Atualizar(id, ativoAtualizado);
        if (!atualizado)
        {
            return NotFound(new { mensagem = $"Ativo com id {id} não encontrado." });
        }

        return NoContent();
    }

    [HttpDelete("{id:int}")]
    public IActionResult Remover(int id)
    {
        var removido = _ativoService.Remover(id);
        if (!removido)
        {
            return NotFound(new { mensagem = $"Ativo com id {id} não encontrado." });
        }

        return NoContent();
    }
}
