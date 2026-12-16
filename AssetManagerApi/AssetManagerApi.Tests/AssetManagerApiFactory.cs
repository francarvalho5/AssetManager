using AssetManagerApi.Data;
using AssetManagerApi.DTOs;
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
    private readonly Dictionary<string, decimal> _prices = new(StringComparer.OrdinalIgnoreCase);

    public bool SimulateUnavailable { get; set; }

    public void SetPrice(string ticker, decimal price)
    {
        _prices[ticker.Trim().ToUpperInvariant()] = price;
    }

    public Task<QuoteResponseDto?> ObterCotacaoAsync(string ticker, CancellationToken cancellationToken = default)
    {
        if (SimulateUnavailable)
        {
            throw new QuotesServiceUnavailableException("Serviço de cotações indisponível (teste).");
        }

        var normalized = ticker.Trim().ToUpperInvariant();
        if (!_prices.TryGetValue(normalized, out var price))
        {
            return Task.FromResult<QuoteResponseDto?>(null);
        }

        return Task.FromResult<QuoteResponseDto?>(new QuoteResponseDto
        {
            Ticker = normalized,
            Price = price,
            Currency = "BRL",
            Source = "FakeQuotesClient",
            UpdatedAtUtc = DateTime.UtcNow
        });
    }
}

public sealed class AssetManagerApiFactory : WebApplicationFactory<Program>
{
    public const string DemoUser = "admin";
    public const string DemoPassword = "TestPassword@2026!";

    private readonly string _databaseName = $"AssetManagerIntegration_{Guid.NewGuid():N}";

    public FakeQuotesClient QuotesClient { get; } = new();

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

        builder.ConfigureServices(services =>
        {
            services.RemoveAll<DbContextOptions<AppDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<AppDbContext>>();
            services.AddDbContext<AppDbContext>(options =>
                options.UseInMemoryDatabase(_databaseName));

            services.RemoveAll<IQuotesClient>();
            services.AddSingleton<IQuotesClient>(QuotesClient);
        });
    }
}
