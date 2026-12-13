using System.Text.Json;
using AssetManagerQuotesApi.Models;

namespace AssetManagerQuotesApi.Services;

public sealed class YahooFinanceQuoteProvider : IQuoteProvider
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<YahooFinanceQuoteProvider> _logger;

    public YahooFinanceQuoteProvider(HttpClient httpClient, ILogger<YahooFinanceQuoteProvider> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
    }

    public async Task<QuoteDto?> FetchQuoteAsync(string normalizedTicker, CancellationToken cancellationToken = default)
    {
        var yahooSymbol = BuildYahooSymbol(normalizedTicker);
        var requestUrl = $"v8/finance/chart/{Uri.EscapeDataString(yahooSymbol)}?interval=1d&range=1d";

        using var response = await _httpClient.GetAsync(requestUrl, cancellationToken);

        if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            return null;
        }

        if (!response.IsSuccessStatusCode)
        {
            _logger.LogWarning(
                "Yahoo Finance retornou status {StatusCode} para o símbolo {Symbol}.",
                (int)response.StatusCode,
                yahooSymbol);
            throw new HttpRequestException($"Provedor externo retornou status {(int)response.StatusCode}.");
        }

        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        using var document = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);

        if (!document.RootElement.TryGetProperty("chart", out var chart) ||
            !chart.TryGetProperty("result", out var results) ||
            results.ValueKind != JsonValueKind.Array ||
            results.GetArrayLength() == 0)
        {
            return null;
        }

        var firstResult = results[0];
        if (!firstResult.TryGetProperty("meta", out var meta) ||
            !meta.TryGetProperty("regularMarketPrice", out var priceElement) ||
            !priceElement.TryGetDecimal(out var price) ||
            price <= 0)
        {
            return null;
        }

        var currency = meta.TryGetProperty("currency", out var currencyElement) &&
                       currencyElement.ValueKind == JsonValueKind.String
            ? currencyElement.GetString() ?? "BRL"
            : "BRL";

        return new QuoteDto
        {
            Ticker = normalizedTicker,
            Price = Math.Round(price, 2, MidpointRounding.AwayFromZero),
            Currency = currency,
            Source = "YahooFinance",
            UpdatedAtUtc = DateTime.UtcNow
        };
    }

    internal static string BuildYahooSymbol(string normalizedTicker)
    {
        if (normalizedTicker.Contains('.') || normalizedTicker.Contains('-'))
        {
            return normalizedTicker;
        }

        return $"{normalizedTicker}.SA";
    }
}
