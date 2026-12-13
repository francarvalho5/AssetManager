using AssetManagerQuotesApi.Models;
using AssetManagerQuotesApi.Services;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;

namespace AssetManagerQuotesApi.Tests;

public class QuoteServiceTests
{
    private sealed class FakeQuoteProvider : IQuoteProvider
    {
        private readonly Dictionary<string, QuoteDto> _quotes;
        public int CallCount { get; private set; }

        public FakeQuoteProvider(Dictionary<string, QuoteDto> quotes)
        {
            _quotes = quotes;
        }

        public Task<QuoteDto?> FetchQuoteAsync(string normalizedTicker, CancellationToken cancellationToken = default)
        {
            CallCount++;
            _quotes.TryGetValue(normalizedTicker, out var quote);
            return Task.FromResult(quote);
        }
    }

    private static IConfiguration CreateConfiguration() =>
        new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Quotes:CacheMinutes"] = "2"
            })
            .Build();

    [Fact]
    public async Task GetQuoteAsync_DeveNormalizarTickerEUsarCacheEmChamadasRepetidas()
    {
        var provider = new FakeQuoteProvider(new Dictionary<string, QuoteDto>
        {
            ["PETR4"] = new QuoteDto
            {
                Ticker = "PETR4",
                Price = 39.79m,
                Currency = "BRL",
                Source = "YahooFinance",
                UpdatedAtUtc = DateTime.UtcNow
            }
        });
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var service = new QuoteService(provider, cache, CreateConfiguration());

        var primeira = await service.GetQuoteAsync("  petr4  ");
        var segunda = await service.GetQuoteAsync("PETR4");

        Assert.NotNull(primeira);
        Assert.Equal("PETR4", primeira.Ticker);
        Assert.Equal(39.79m, primeira.Price);
        Assert.NotNull(segunda);
        Assert.Equal(1, provider.CallCount);
    }

    [Fact]
    public async Task GetQuoteAsync_QuandoTickerNaoExiste_DeveRetornarNull()
    {
        var provider = new FakeQuoteProvider(new Dictionary<string, QuoteDto>());
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var service = new QuoteService(provider, cache, CreateConfiguration());

        var resultado = await service.GetQuoteAsync("INEXISTENTE99");

        Assert.Null(resultado);
        Assert.Equal(1, provider.CallCount);
    }

    [Fact]
    public async Task GetQuoteAsync_QuandoTickerVazio_DeveRetornarNullSemChamarProvider()
    {
        var provider = new FakeQuoteProvider(new Dictionary<string, QuoteDto>());
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var service = new QuoteService(provider, cache, CreateConfiguration());

        var resultado = await service.GetQuoteAsync("   ");

        Assert.Null(resultado);
        Assert.Equal(0, provider.CallCount);
    }
}
