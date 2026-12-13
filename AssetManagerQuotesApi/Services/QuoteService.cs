using AssetManagerQuotesApi.Models;
using Microsoft.Extensions.Caching.Memory;

namespace AssetManagerQuotesApi.Services;

public sealed class QuoteService : IQuoteService
{
    private readonly IQuoteProvider _provider;
    private readonly IMemoryCache _cache;
    private readonly TimeSpan _cacheDuration;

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

        var quote = await _provider.FetchQuoteAsync(normalized, cancellationToken);
        if (quote is not null)
        {
            _cache.Set(cacheKey, quote, _cacheDuration);
        }

        return quote;
    }
}
