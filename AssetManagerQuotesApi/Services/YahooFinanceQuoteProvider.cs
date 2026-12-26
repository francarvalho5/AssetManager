using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;
using AssetManagerQuotesApi.Models;

namespace AssetManagerQuotesApi.Services;

public sealed partial class YahooFinanceQuoteProvider : IQuoteProvider
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<YahooFinanceQuoteProvider> _logger;

    [GeneratedRegex("^[A-Z]{4}\\d{1,2}[A-Z]?$", RegexOptions.CultureInvariant)]
    private static partial Regex B3TickerRegex();

    public YahooFinanceQuoteProvider(HttpClient httpClient, ILogger<YahooFinanceQuoteProvider> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
    }

    public async Task<QuoteDto?> FetchQuoteAsync(string normalizedTicker, CancellationToken cancellationToken = default)
    {
        var ticker = normalizedTicker.Trim().ToUpperInvariant();
        if (string.IsNullOrWhiteSpace(ticker))
        {
            return null;
        }

        var candidates = BuildCandidateSymbols(ticker);

        foreach (var yahooSymbol in candidates)
        {
            var quote = await FetchSingleSymbolAsync(ticker, yahooSymbol, cancellationToken);
            if (quote is not null)
            {
                return quote;
            }
        }

        return null;
    }

    private async Task<QuoteDto?> FetchSingleSymbolAsync(
        string normalizedTicker,
        string yahooSymbol,
        CancellationToken cancellationToken)
    {
        var requestUrl = $"v8/finance/chart/{Uri.EscapeDataString(yahooSymbol)}?interval=1d&range=1d";

        using var response = await _httpClient.GetAsync(requestUrl, cancellationToken);

        if (response.StatusCode == HttpStatusCode.NotFound)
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

        string currency;
        if (meta.TryGetProperty("currency", out var currencyElement) &&
            currencyElement.ValueKind == JsonValueKind.String &&
            !string.IsNullOrWhiteSpace(currencyElement.GetString()))
        {
            currency = currencyElement.GetString()!.Trim();
        }
        else if (yahooSymbol.EndsWith(".SA", StringComparison.OrdinalIgnoreCase))
        {
            currency = "BRL";
        }
        else
        {
            currency = string.Empty;
        }

        return new QuoteDto
        {
            Ticker = normalizedTicker,
            Price = price,
            Currency = currency,
            Source = "YahooFinance",
            UpdatedAtUtc = DateTime.UtcNow
        };
    }

    internal static IReadOnlyList<string> BuildCandidateSymbols(string normalizedTicker)
    {
        if (normalizedTicker.Contains('.') || normalizedTicker.Contains('-') || normalizedTicker.Contains('='))
        {
            return [normalizedTicker];
        }

        if (B3TickerRegex().IsMatch(normalizedTicker))
        {
            return [$"{normalizedTicker}.SA", normalizedTicker];
        }

        return [normalizedTicker, $"{normalizedTicker}.SA"];
    }
}
