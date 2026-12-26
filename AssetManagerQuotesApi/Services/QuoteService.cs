using System.Text.RegularExpressions;
using AssetManagerQuotesApi.Models;
using Microsoft.Extensions.Caching.Memory;

namespace AssetManagerQuotesApi.Services;

public sealed partial class QuoteService : IQuoteService
{
    private readonly IQuoteProvider _provider;
    private readonly IMemoryCache _cache;
    private readonly TimeSpan _cacheDuration;

    [GeneratedRegex("^[A-Z]{3}$", RegexOptions.CultureInvariant)]
    private static partial Regex IsoCurrencyRegex();

    public QuoteService(IQuoteProvider provider, IMemoryCache cache, IConfiguration configuration)
    {
        _provider = provider;
        _cache = cache;

        var cacheMinutes = configuration.GetValue<int?>("Quotes:CacheMinutes") ?? 2;
        _cacheDuration = TimeSpan.FromMinutes(Math.Max(1, cacheMinutes));
    }

    public async Task<QuoteDto?> GetQuoteAsync(string ticker, CancellationToken cancellationToken = default)
    {
        var normalized = ticker.Trim().ToUpperInvariant();
        if (string.IsNullOrWhiteSpace(normalized))
        {
            return null;
        }

        var cacheKey = $"quote:{normalized}";
        if (_cache.TryGetValue(cacheKey, out QuoteDto? cachedQuote) && cachedQuote is not null)
        {
            return cachedQuote;
        }

        var rawQuote = await _provider.FetchQuoteAsync(normalized, cancellationToken);
        if (rawQuote is null || rawQuote.Price <= 0)
        {
            return null;
        }

        var finalQuote = await NormalizeAndConvertToBrlAsync(rawQuote, cancellationToken);
        if (finalQuote is null)
        {
            return null;
        }

        _cache.Set(cacheKey, finalQuote, _cacheDuration);
        return finalQuote;
    }

    private async Task<QuoteDto?> NormalizeAndConvertToBrlAsync(
        QuoteDto rawQuote,
        CancellationToken cancellationToken)
    {
        var rawCurrency = rawQuote.Currency?.Trim() ?? string.Empty;

        if (string.Equals(rawCurrency, "BRL", StringComparison.OrdinalIgnoreCase))
        {
            var roundedPrice = Math.Round(rawQuote.Price, 2, MidpointRounding.AwayFromZero);
            if (roundedPrice < 0.01m)
            {
                return null;
            }

            return new QuoteDto
            {
                Ticker = rawQuote.Ticker,
                Price = roundedPrice,
                Currency = "BRL",
                Source = rawQuote.Source,
                UpdatedAtUtc = rawQuote.UpdatedAtUtc,
                OriginalPrice = null,
                OriginalCurrency = null,
                ExchangeRate = null
            };
        }

        if (!IsoCurrencyRegex().IsMatch(rawCurrency))
        {
            return null;
        }

        var rawRate = await GetExchangeRateToBrlAsync(rawCurrency, cancellationToken);
        if (rawRate is null || rawRate.Value <= 0)
        {
            return null;
        }

        var convertedPrice = Math.Round(rawQuote.Price * rawRate.Value, 2, MidpointRounding.AwayFromZero);
        if (convertedPrice < 0.01m)
        {
            return null;
        }

        return new QuoteDto
        {
            Ticker = rawQuote.Ticker,
            Price = convertedPrice,
            Currency = "BRL",
            Source = rawQuote.Source,
            UpdatedAtUtc = rawQuote.UpdatedAtUtc,
            OriginalPrice = Math.Round(rawQuote.Price, 2, MidpointRounding.AwayFromZero),
            OriginalCurrency = rawCurrency,
            ExchangeRate = Math.Round(rawRate.Value, 4, MidpointRounding.AwayFromZero)
        };
    }

    private async Task<decimal?> GetExchangeRateToBrlAsync(
        string originalCurrency,
        CancellationToken cancellationToken)
    {
        var fxCacheKey = $"fx:{originalCurrency}BRL";
        if (_cache.TryGetValue(fxCacheKey, out decimal cachedRate) && cachedRate > 0)
        {
            return cachedRate;
        }

        var fxSymbol = $"{originalCurrency}BRL=X";
        var fxQuote = await _provider.FetchQuoteAsync(fxSymbol, cancellationToken);
        if (fxQuote is null || fxQuote.Price <= 0)
        {
            return null;
        }

        _cache.Set(fxCacheKey, fxQuote.Price, _cacheDuration);
        return fxQuote.Price;
    }
}
