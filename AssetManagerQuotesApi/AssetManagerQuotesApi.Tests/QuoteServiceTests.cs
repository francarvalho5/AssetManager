using AssetManagerQuotesApi.Models;
using AssetManagerQuotesApi.Services;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;

namespace AssetManagerQuotesApi.Tests;

public class QuoteServiceTests
{
    private sealed class FakeQuoteProvider : IQuoteProvider
    {
        private readonly Dictionary<string, Func<QuoteDto?>> _handlers;
        public List<string> RequestedTickers { get; } = [];
        public int CallCount => RequestedTickers.Count;

        public FakeQuoteProvider(Dictionary<string, QuoteDto> quotes)
        {
            _handlers = quotes.ToDictionary(
                kvp => kvp.Key,
                kvp => new Func<QuoteDto?>(() => kvp.Value),
                StringComparer.OrdinalIgnoreCase);
        }

        public FakeQuoteProvider(Dictionary<string, Func<QuoteDto?>> handlers)
        {
            _handlers = new Dictionary<string, Func<QuoteDto?>>(handlers, StringComparer.OrdinalIgnoreCase);
        }

        public Task<QuoteDto?> FetchQuoteAsync(string normalizedTicker, CancellationToken cancellationToken = default)
        {
            RequestedTickers.Add(normalizedTicker);
            if (_handlers.TryGetValue(normalizedTicker, out var handler))
            {
                return Task.FromResult(handler());
            }

            return Task.FromResult<QuoteDto?>(null);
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
        Assert.Equal("BRL", primeira.Currency);
        Assert.Null(primeira.OriginalPrice);
        Assert.Null(primeira.OriginalCurrency);
        Assert.Null(primeira.ExchangeRate);
        Assert.NotNull(segunda);
        Assert.Equal(1, provider.CallCount);
    }

    [Fact]
    public async Task GetQuoteAsync_QuandoAtivoEmUsd_DeveConverterParaBrlEPreencherMetadadosCambiais()
    {
        var provider = new FakeQuoteProvider(new Dictionary<string, QuoteDto>
        {
            ["NVDA"] = new QuoteDto
            {
                Ticker = "NVDA",
                Price = 180.004m,
                Currency = "USD",
                Source = "YahooFinance",
                UpdatedAtUtc = DateTime.UtcNow
            },
            ["USDBRL=X"] = new QuoteDto
            {
                Ticker = "USDBRL=X",
                Price = 5.80004m,
                Currency = "BRL",
                Source = "YahooFinance",
                UpdatedAtUtc = DateTime.UtcNow
            }
        });
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var service = new QuoteService(provider, cache, CreateConfiguration());

        var resultado = await service.GetQuoteAsync("nvda");

        Assert.NotNull(resultado);
        Assert.Equal("NVDA", resultado.Ticker);
        Assert.Equal("BRL", resultado.Currency);
        Assert.Equal(1044.03m, resultado.Price);
        Assert.Equal(180.00m, resultado.OriginalPrice);
        Assert.Equal("USD", resultado.OriginalCurrency);
        Assert.Equal(5.8000m, resultado.ExchangeRate);
        Assert.Equal(["NVDA", "USDBRL=X"], provider.RequestedTickers);
    }

    [Fact]
    public async Task GetQuoteAsync_QuandoDoisAtivosEmUsdNoTtl_DeveConsultarCambioApenasUmaVez()
    {
        var provider = new FakeQuoteProvider(new Dictionary<string, QuoteDto>
        {
            ["NVDA"] = new QuoteDto
            {
                Ticker = "NVDA",
                Price = 180.00m,
                Currency = "USD",
                Source = "YahooFinance",
                UpdatedAtUtc = DateTime.UtcNow
            },
            ["NFLX"] = new QuoteDto
            {
                Ticker = "NFLX",
                Price = 900.00m,
                Currency = "USD",
                Source = "YahooFinance",
                UpdatedAtUtc = DateTime.UtcNow
            },
            ["USDBRL=X"] = new QuoteDto
            {
                Ticker = "USDBRL=X",
                Price = 5.80m,
                Currency = "BRL",
                Source = "YahooFinance",
                UpdatedAtUtc = DateTime.UtcNow
            }
        });
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var service = new QuoteService(provider, cache, CreateConfiguration());

        var nvda = await service.GetQuoteAsync("NVDA");
        var nflx = await service.GetQuoteAsync("NFLX");

        Assert.NotNull(nvda);
        Assert.Equal(1044.00m, nvda.Price);
        Assert.NotNull(nflx);
        Assert.Equal(5220.00m, nflx.Price);
        Assert.Equal(1, provider.RequestedTickers.Count(t => t == "USDBRL=X"));
    }

    [Fact]
    public async Task GetQuoteAsync_QuandoCambioNaoEncontrado_DeveRetornarNullSemRetornarPrecoEstrangeiro()
    {
        var provider = new FakeQuoteProvider(new Dictionary<string, QuoteDto>
        {
            ["NVDA"] = new QuoteDto
            {
                Ticker = "NVDA",
                Price = 180.00m,
                Currency = "USD",
                Source = "YahooFinance",
                UpdatedAtUtc = DateTime.UtcNow
            }
        });
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var service = new QuoteService(provider, cache, CreateConfiguration());

        var resultado = await service.GetQuoteAsync("NVDA");

        Assert.Null(resultado);
        Assert.Equal(["NVDA", "USDBRL=X"], provider.RequestedTickers);
    }

    [Fact]
    public async Task GetQuoteAsync_QuandoMoedaNaoIsoComoGBp_DeveRetornarNullSemConsultarCambio()
    {
        var provider = new FakeQuoteProvider(new Dictionary<string, QuoteDto>
        {
            ["AZN.L"] = new QuoteDto
            {
                Ticker = "AZN.L",
                Price = 11500m,
                Currency = "GBp",
                Source = "YahooFinance",
                UpdatedAtUtc = DateTime.UtcNow
            }
        });
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var service = new QuoteService(provider, cache, CreateConfiguration());

        var resultado = await service.GetQuoteAsync("AZN.L");

        Assert.Null(resultado);
        Assert.Equal(["AZN.L"], provider.RequestedTickers);
    }

    [Fact]
    public async Task GetQuoteAsync_QuandoCambioFalhaComErroTransitorio_DevePropagarExcecao()
    {
        var provider = new FakeQuoteProvider(new Dictionary<string, Func<QuoteDto?>>
        {
            ["NVDA"] = () => new QuoteDto
            {
                Ticker = "NVDA",
                Price = 180.00m,
                Currency = "USD",
                Source = "YahooFinance",
                UpdatedAtUtc = DateTime.UtcNow
            },
            ["USDBRL=X"] = () => throw new HttpRequestException("Yahoo Finance 503")
        });
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var service = new QuoteService(provider, cache, CreateConfiguration());

        await Assert.ThrowsAsync<HttpRequestException>(() => service.GetQuoteAsync("NVDA"));
    }

    [Fact]
    public async Task GetQuoteAsync_QuandoPrecoConvertidoMenorQueUmCentavo_DeveRetornarNull()
    {
        var provider = new FakeQuoteProvider(new Dictionary<string, QuoteDto>
        {
            ["PENNY"] = new QuoteDto
            {
                Ticker = "PENNY",
                Price = 0.0005m,
                Currency = "USD",
                Source = "YahooFinance",
                UpdatedAtUtc = DateTime.UtcNow
            },
            ["USDBRL=X"] = new QuoteDto
            {
                Ticker = "USDBRL=X",
                Price = 5.00m,
                Currency = "BRL",
                Source = "YahooFinance",
                UpdatedAtUtc = DateTime.UtcNow
            }
        });
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var service = new QuoteService(provider, cache, CreateConfiguration());

        var resultado = await service.GetQuoteAsync("PENNY");

        Assert.Null(resultado);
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
