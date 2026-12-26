using AssetManagerApi.Data;
using AssetManagerApi.DTOs;
using AssetManagerApi.Models;
using AssetManagerApi.Services;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace AssetManagerApi.Tests;

public sealed class FakeQuotesClient : IQuotesClient
{
    private readonly Dictionary<string, QuoteResponseDto> _quotes = new(StringComparer.OrdinalIgnoreCase);

    public bool SimulateUnavailable { get; set; }
    public int CallCount { get; private set; }

    public void SetPrice(string ticker, decimal price)
    {
        var normalized = ticker.Trim().ToUpperInvariant();
        _quotes[normalized] = new QuoteResponseDto
        {
            Ticker = normalized,
            Price = price,
            Currency = "BRL",
            Source = "FakeQuotesClient",
            UpdatedAtUtc = DateTime.UtcNow
        };
    }

    public void SetQuote(string ticker, QuoteResponseDto quote)
    {
        var normalized = ticker.Trim().ToUpperInvariant();
        _quotes[normalized] = quote;
    }

    public Task<QuoteResponseDto?> ObterCotacaoAsync(string ticker, CancellationToken cancellationToken = default)
    {
        CallCount++;

        if (SimulateUnavailable)
        {
            throw new QuotesServiceUnavailableException("Serviço de cotações indisponível (teste).");
        }

        var normalized = ticker.Trim().ToUpperInvariant();
        if (!_quotes.TryGetValue(normalized, out var quote))
        {
            return Task.FromResult<QuoteResponseDto?>(null);
        }

        return Task.FromResult<QuoteResponseDto?>(quote);
    }
}

public sealed class FakeAnalyticsClient : IAnalyticsClient
{
    public bool SimulateUnavailable { get; set; }
    public List<Ativo> LastReceivedAtivos { get; private set; } = [];

    public Task<PortfolioAnalyticsResponseDto> CalcularAnalyticsAsync(
        IEnumerable<Ativo> ativos,
        CancellationToken cancellationToken = default)
    {
        if (SimulateUnavailable)
        {
            throw new AnalyticsServiceUnavailableException("Serviço de analytics indisponível (teste).");
        }

        var lista = ativos.ToList();
        LastReceivedAtivos = lista;

        if (lista.Count == 0)
        {
            return Task.FromResult(new PortfolioAnalyticsResponseDto
            {
                ValorTotal = 0m,
                TotalAtivos = 0,
                Posicoes = [],
                AlocacaoPorTipo = [],
                Concentracao = new ConcentracaoCarteiraDto
                {
                    MaiorPosicao = null,
                    IndiceHhi = 0m,
                    Nivel = "N/A"
                }
            });
        }

        var valorTotal = lista.Sum(a => a.PrecoAtual * a.Quantidade);
        var posicoes = lista
            .Select(a =>
            {
                var valorPosicao = a.PrecoAtual * a.Quantidade;
                var percentual = valorTotal > 0 ? Math.Round(valorPosicao / valorTotal * 100m, 2) : 0m;
                return new PosicaoAnalyticsDto
                {
                    Ticker = a.Ticker,
                    Nome = a.Nome,
                    Tipo = a.Tipo,
                    PrecoAtual = Math.Round(a.PrecoAtual, 2),
                    Quantidade = Math.Round(a.Quantidade, 4),
                    ValorPosicao = Math.Round(valorPosicao, 2),
                    PercentualCarteira = percentual
                };
            })
            .OrderByDescending(p => p.ValorPosicao)
            .ThenBy(p => p.Ticker, StringComparer.Ordinal)
            .ToList();

        var alocacao = lista
            .GroupBy(a => a.Tipo)
            .Select(g =>
            {
                var valorTipo = g.Sum(a => a.PrecoAtual * a.Quantidade);
                return new AlocacaoPorTipoDto
                {
                    Tipo = g.Key,
                    ValorTotal = Math.Round(valorTipo, 2),
                    Percentual = valorTotal > 0 ? Math.Round(valorTipo / valorTotal * 100m, 2) : 0m,
                    QuantidadeAtivos = g.Count()
                };
            })
            .OrderByDescending(a => a.ValorTotal)
            .ThenBy(a => a.Tipo, StringComparer.Ordinal)
            .ToList();

        var hhi = Math.Round(
            lista.Sum(a =>
            {
                var pct = (a.PrecoAtual * a.Quantidade) / valorTotal * 100m;
                return pct * pct;
            }),
            2);

        var nivel = hhi < 1500m ? "Baixa" : hhi <= 2500m ? "Moderada" : "Alta";

        return Task.FromResult(new PortfolioAnalyticsResponseDto
        {
            ValorTotal = Math.Round(valorTotal, 2),
            TotalAtivos = posicoes.Count,
            Posicoes = posicoes,
            AlocacaoPorTipo = alocacao,
            Concentracao = new ConcentracaoCarteiraDto
            {
                MaiorPosicao = new MaiorPosicaoDto
                {
                    Ticker = posicoes[0].Ticker,
                    PercentualCarteira = posicoes[0].PercentualCarteira
                },
                IndiceHhi = hhi,
                Nivel = nivel
            }
        });
    }
}

public sealed class AssetManagerApiFactory : WebApplicationFactory<Program>
{
    public const string DemoUser = "admin";
    public const string DemoPassword = "TestPassword@2026!";

    private readonly string _databaseName = $"AssetManagerIntegration_{Guid.NewGuid():N}";

    public FakeQuotesClient QuotesClient { get; } = new();
    public FakeAnalyticsClient AnalyticsClient { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        builder.UseSetting("Jwt:Key", "chave-super-secreta-de-teste-integracao-com-mais-de-32-bytes");
        builder.UseSetting("Jwt:Issuer", "AssetManagerApi.Tests");
        builder.UseSetting("Jwt:Audience", "AssetManagerClients.Tests");
        builder.UseSetting("Jwt:ExpirationMinutes", "60");
        builder.UseSetting("Auth:DemoUser", DemoUser);
        builder.UseSetting("Auth:DemoPassword", DemoPassword);
        builder.UseSetting("QuotesApi:BaseUrl", "http://quotes-fake.local");
        builder.UseSetting("AnalyticsApi:BaseUrl", "http://analytics-fake.local");

        builder.ConfigureServices(services =>
        {
            services.RemoveAll<DbContextOptions<AppDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<AppDbContext>>();
            services.AddDbContext<AppDbContext>(options =>
                options.UseInMemoryDatabase(_databaseName));

            services.RemoveAll<IQuotesClient>();
            services.AddSingleton<IQuotesClient>(QuotesClient);

            services.RemoveAll<IAnalyticsClient>();
            services.AddSingleton<IAnalyticsClient>(AnalyticsClient);
        });
    }
}
