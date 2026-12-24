using System.Net.Http.Json;
using AssetManagerApi.DTOs;
using AssetManagerApi.Models;

namespace AssetManagerApi.Services;

public sealed class AnalyticsHttpClient : IAnalyticsClient
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<AnalyticsHttpClient> _logger;

    public AnalyticsHttpClient(HttpClient httpClient, ILogger<AnalyticsHttpClient> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
    }

    public async Task<PortfolioAnalyticsResponseDto> CalcularAnalyticsAsync(
        IEnumerable<Ativo> ativos,
        CancellationToken cancellationToken = default)
    {
        var payload = new PortfolioAnalyticsRequestDto
        {
            Ativos = ativos.Select(a => new AtivoAnalyticsItemDto
            {
                Ticker = a.Ticker,
                Nome = a.Nome,
                Tipo = a.Tipo,
                PrecoAtual = a.PrecoAtual,
                Quantidade = a.Quantidade
            }).ToList()
        };

        try
        {
            using var response = await _httpClient.PostAsJsonAsync(
                "api/analytics/portfolio",
                payload,
                cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning(
                    "AssetManagerAnalyticsApi retornou status {StatusCode}.",
                    (int)response.StatusCode);
                throw new AnalyticsServiceUnavailableException(
                    $"O serviço de analytics retornou erro HTTP {(int)response.StatusCode}.");
            }

            var resultado = await response.Content.ReadFromJsonAsync<PortfolioAnalyticsResponseDto>(
                cancellationToken: cancellationToken);

            if (resultado is null)
            {
                throw new AnalyticsServiceUnavailableException(
                    "Resposta vazia recebida do serviço de analytics.");
            }

            return resultado;
        }
        catch (AnalyticsServiceUnavailableException)
        {
            throw;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            _logger.LogError(ex, "Falha de comunicação com a AssetManagerAnalyticsApi.");
            throw new AnalyticsServiceUnavailableException(
                "Não foi possível se comunicar com o serviço de analytics.", ex);
        }
    }
}
