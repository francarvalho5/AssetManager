using System.Net;
using System.Net.Http.Json;
using AssetManagerApi.DTOs;

namespace AssetManagerApi.Services;

public sealed class QuotesHttpClient : IQuotesClient
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<QuotesHttpClient> _logger;

    public QuotesHttpClient(HttpClient httpClient, ILogger<QuotesHttpClient> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
    }

    public async Task<QuoteResponseDto?> ObterCotacaoAsync(string ticker, CancellationToken cancellationToken = default)
    {
        try
        {
            using var response = await _httpClient.GetAsync(
                $"api/quotes/{Uri.EscapeDataString(ticker.Trim().ToUpperInvariant())}",
                cancellationToken);

            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                return null;
            }

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning(
                    "AssetManagerQuotesApi retornou status {StatusCode} para {Ticker}.",
                    (int)response.StatusCode,
                    ticker);
                throw new QuotesServiceUnavailableException(
                    $"O serviço de cotações retornou erro HTTP {(int)response.StatusCode}.");
            }

            return await response.Content.ReadFromJsonAsync<QuoteResponseDto>(cancellationToken: cancellationToken);
        }
        catch (QuotesServiceUnavailableException)
        {
            throw;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            _logger.LogError(ex, "Falha de comunicação com a AssetManagerQuotesApi para {Ticker}.", ticker);
            throw new QuotesServiceUnavailableException(
                "Não foi possível se comunicar com o serviço de cotações.", ex);
        }
    }
}
