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
    private readonly IQuotesClient _quotesClient;
    private readonly IAnalyticsClient _analyticsClient;

    public AtivosController(
        IAtivoService ativoService,
        IQuotesClient quotesClient,
        IAnalyticsClient analyticsClient)
    {
        _ativoService = ativoService;
        _quotesClient = quotesClient;
        _analyticsClient = analyticsClient;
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

    [HttpGet("cotacao/{ticker}")]
    public async Task<ActionResult<QuoteResponseDto>> ObterCotacao(
        string ticker,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(ticker))
        {
            return Problem(
                statusCode: StatusCodes.Status400BadRequest,
                title: "Ticker inválido",
                detail: "O ticker informado não pode ser vazio.");
        }

        var tickerNormalizado = ticker.Trim().ToUpperInvariant();

        try
        {
            var cotacao = await _quotesClient.ObterCotacaoAsync(tickerNormalizado, cancellationToken);
            if (!CotacaoValidaEmBrl(cotacao))
            {
                return Problem(
                    statusCode: StatusCodes.Status404NotFound,
                    title: "Cotação não encontrada",
                    detail: $"Não foi possível encontrar uma cotação válida para o ticker '{tickerNormalizado}'.");
            }

            return Ok(cotacao);
        }
        catch (QuotesServiceUnavailableException)
        {
            return Problem(
                statusCode: StatusCodes.Status503ServiceUnavailable,
                title: "Serviço de cotações indisponível",
                detail: "O serviço de cotações está indisponível no momento. Informe o preço manualmente ou tente novamente mais tarde.");
        }
    }

    [HttpPost]
    public async Task<ActionResult<Ativo>> Criar(
        [FromBody] CriarAtivoRequestDto novoAtivo,
        CancellationToken cancellationToken)
    {
        var tickerNormalizado = novoAtivo.Ticker.Trim().ToUpperInvariant();
        if (_ativoService.TickerExiste(tickerNormalizado))
        {
            return Conflict(new { mensagem = $"Já existe um ativo cadastrado com o ticker '{tickerNormalizado}'." });
        }

        decimal precoResolvido;
        if (novoAtivo.PrecoAtual.HasValue)
        {
            precoResolvido = novoAtivo.PrecoAtual.Value;
        }
        else
        {
            QuoteResponseDto? cotacao;
            try
            {
                cotacao = await _quotesClient.ObterCotacaoAsync(tickerNormalizado, cancellationToken);
            }
            catch (QuotesServiceUnavailableException)
            {
                return Problem(
                    statusCode: StatusCodes.Status503ServiceUnavailable,
                    title: "Serviço de cotações indisponível",
                    detail: "O serviço de cotações está indisponível no momento. Informe o preço manualmente ou tente novamente mais tarde.");
            }

            if (!CotacaoValidaEmBrl(cotacao))
            {
                return Problem(
                    statusCode: StatusCodes.Status422UnprocessableEntity,
                    title: "Cotação não encontrada",
                    detail: $"Não foi possível obter a cotação automática para o ticker '{tickerNormalizado}'. Informe o preço manualmente.");
            }

            precoResolvido = cotacao!.Price;
        }

        var criado = _ativoService.Criar(new AtivoRequestDto
        {
            Ticker = novoAtivo.Ticker,
            Nome = novoAtivo.Nome,
            Tipo = novoAtivo.Tipo,
            PrecoAtual = precoResolvido,
            Quantidade = novoAtivo.Quantidade
        });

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

    [HttpPost("atualizar-cotacoes")]
    public async Task<ActionResult<SincronizacaoCotacoesResultDto>> AtualizarCotacoes(CancellationToken cancellationToken)
    {
        var ativos = _ativoService.ObterTodos(null);
        var resultado = new SincronizacaoCotacoesResultDto
        {
            TotalAtivos = ativos.Count
        };

        try
        {
            foreach (var ativo in ativos)
            {
                var cotacao = await _quotesClient.ObterCotacaoAsync(ativo.Ticker, cancellationToken);
                if (!CotacaoValidaEmBrl(cotacao))
                {
                    resultado.NaoEncontrados.Add(ativo.Ticker);
                    continue;
                }

                var atualizado = _ativoService.Atualizar(ativo.Id, new AtivoRequestDto
                {
                    Ticker = ativo.Ticker,
                    Nome = ativo.Nome,
                    Tipo = ativo.Tipo,
                    PrecoAtual = cotacao!.Price,
                    Quantidade = ativo.Quantidade
                });

                if (atualizado)
                {
                    resultado.Atualizados++;
                }
            }

            return Ok(resultado);
        }
        catch (QuotesServiceUnavailableException)
        {
            return StatusCode(
                StatusCodes.Status503ServiceUnavailable,
                new
                {
                    mensagem = "Serviço de cotações indisponível no momento. Os preços atuais foram mantidos."
                });
        }
    }

    [HttpGet("analytics")]
    public async Task<ActionResult<PortfolioAnalyticsResponseDto>> ObterAnalytics(
        CancellationToken cancellationToken)
    {
        var ativos = _ativoService.ObterTodos(null);

        try
        {
            var resultado = await _analyticsClient.CalcularAnalyticsAsync(ativos, cancellationToken);
            return Ok(resultado);
        }
        catch (AnalyticsServiceUnavailableException)
        {
            return Problem(
                statusCode: StatusCodes.Status503ServiceUnavailable,
                title: "Serviço de analytics indisponível",
                detail: "O serviço de analytics está indisponível no momento. Os demais recursos continuam operacionais.");
        }
    }

    private static bool CotacaoValidaEmBrl(QuoteResponseDto? cotacao) =>
        cotacao is not null &&
        cotacao.Price >= 0.01m &&
        string.Equals(cotacao.Currency?.Trim(), "BRL", StringComparison.OrdinalIgnoreCase);
}
