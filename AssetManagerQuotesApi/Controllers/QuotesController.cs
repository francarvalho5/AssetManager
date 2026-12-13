using AssetManagerQuotesApi.Models;
using AssetManagerQuotesApi.Services;
using Microsoft.AspNetCore.Mvc;

namespace AssetManagerQuotesApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class QuotesController : ControllerBase
{
    private readonly IQuoteService _quoteService;
    private readonly ILogger<QuotesController> _logger;

    public QuotesController(IQuoteService quoteService, ILogger<QuotesController> logger)
    {
        _quoteService = quoteService;
        _logger = logger;
    }

    [HttpGet("{ticker}")]
    public async Task<ActionResult<QuoteDto>> GetByTicker(string ticker, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(ticker))
        {
            return BadRequest(new { mensagem = "Informe um ticker válido." });
        }

        try
        {
            var quote = await _quoteService.GetQuoteAsync(ticker, cancellationToken);
            if (quote is null)
            {
                return NotFound(new { mensagem = $"Cotação não encontrada para o ticker '{ticker.Trim().ToUpperInvariant()}'." });
            }

            return Ok(quote);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            _logger.LogError(ex, "Falha ao consultar provedor externo de cotações para {Ticker}.", ticker);
            return StatusCode(
                StatusCodes.Status503ServiceUnavailable,
                new { mensagem = "Provedor externo de cotações indisponível no momento." });
        }
    }
}
