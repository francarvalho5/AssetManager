using System.Net;
using System.Text;
using AssetManagerQuotesApi.Services;
using Microsoft.Extensions.Logging.Abstractions;

namespace AssetManagerQuotesApi.Tests;

public class YahooFinanceQuoteProviderTests
{
    private sealed class StubHttpMessageHandler : HttpMessageHandler
    {
        private readonly Func<HttpRequestMessage, HttpResponseMessage> _responder;
        public List<string> RequestedUrls { get; } = [];

        public StubHttpMessageHandler(Func<HttpRequestMessage, HttpResponseMessage> responder)
        {
            _responder = responder;
        }

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            RequestedUrls.Add(request.RequestUri?.PathAndQuery ?? string.Empty);
            return Task.FromResult(_responder(request));
        }
    }

    private static HttpResponseMessage JsonResponse(string json, HttpStatusCode status = HttpStatusCode.OK) =>
        new(status)
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json")
        };

    private static string ChartJson(decimal price, string? currency = null)
    {
        var currencyField = currency is null ? string.Empty : $",\"currency\":\"{currency}\"";
        return $"{{\"chart\":{{\"result\":[{{\"meta\":{{\"regularMarketPrice\":{price.ToString(System.Globalization.CultureInfo.InvariantCulture)}{currencyField}}}}}]}}}}";
    }

    private static YahooFinanceQuoteProvider CreateProvider(StubHttpMessageHandler handler)
    {
        var client = new HttpClient(handler)
        {
            BaseAddress = new Uri("https://query1.finance.yahoo.com/")
        };
        return new YahooFinanceQuoteProvider(client, NullLogger<YahooFinanceQuoteProvider>.Instance);
    }

    [Theory]
    [InlineData("PETR4", "PETR4.SA")]
    [InlineData("HGLG11", "HGLG11.SA")]
    [InlineData("AAPL34", "AAPL34.SA")]
    [InlineData("PETR4F", "PETR4F.SA")]
    public async Task FetchQuoteAsync_HeuristicaB3_DeveTentarSufixoSaPrimeiroEmUmaUnicaRequisicao(
        string ticker,
        string expectedYahooSymbol)
    {
        var handler = new StubHttpMessageHandler(_ => JsonResponse(ChartJson(38.50m, "BRL")));
        var provider = CreateProvider(handler);

        var quote = await provider.FetchQuoteAsync(ticker);

        Assert.NotNull(quote);
        Assert.Equal(ticker, quote.Ticker);
        Assert.Equal(38.50m, quote.Price);
        Assert.Equal("BRL", quote.Currency);
        var url = Assert.Single(handler.RequestedUrls);
        Assert.Contains($"/v8/finance/chart/{expectedYahooSymbol}?", url);
    }

    [Theory]
    [InlineData("NVDA")]
    [InlineData("NFLX")]
    [InlineData("AAPL")]
    [InlineData("VOO")]
    public async Task FetchQuoteAsync_HeuristicaInternacional_DeveTentarTickerPuroPrimeiroEmUmaUnicaRequisicao(
        string ticker)
    {
        var handler = new StubHttpMessageHandler(_ => JsonResponse(ChartJson(180.25m, "USD")));
        var provider = CreateProvider(handler);

        var quote = await provider.FetchQuoteAsync(ticker);

        Assert.NotNull(quote);
        Assert.Equal(ticker, quote.Ticker);
        Assert.Equal(180.25m, quote.Price);
        Assert.Equal("USD", quote.Currency);
        var url = Assert.Single(handler.RequestedUrls);
        Assert.Contains($"/v8/finance/chart/{ticker}?", url);
    }

    [Theory]
    [InlineData("BRK-B", "BRK-B")]
    [InlineData("PETR4.SA", "PETR4.SA")]
    [InlineData("BTC-USD", "BTC-USD")]
    [InlineData("USDBRL=X", "USDBRL%3DX")]
    public async Task FetchQuoteAsync_SimboloExplicito_NaoDeveExecutarFallbackEm404(
        string ticker,
        string expectedEncodedSymbol)
    {
        var handler = new StubHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.NotFound));
        var provider = CreateProvider(handler);

        var quote = await provider.FetchQuoteAsync(ticker);

        Assert.Null(quote);
        var url = Assert.Single(handler.RequestedUrls);
        Assert.Contains($"/v8/finance/chart/{expectedEncodedSymbol}?", url);
    }

    [Fact]
    public async Task FetchQuoteAsync_QuandoPrimeiroCandidatoRetorna404_DeveFazerFallbackParaSegundoCandidato()
    {
        var handler = new StubHttpMessageHandler(req =>
        {
            var path = req.RequestUri?.PathAndQuery ?? string.Empty;
            if (path.Contains("ABCD1.SA"))
            {
                return new HttpResponseMessage(HttpStatusCode.NotFound);
            }

            return JsonResponse(ChartJson(55.10m, "USD"));
        });
        var provider = CreateProvider(handler);

        var quote = await provider.FetchQuoteAsync("ABCD1");

        Assert.NotNull(quote);
        Assert.Equal(55.10m, quote.Price);
        Assert.Equal("USD", quote.Currency);
        Assert.Equal(2, handler.RequestedUrls.Count);
        Assert.Contains("/v8/finance/chart/ABCD1.SA?", handler.RequestedUrls[0]);
        Assert.Contains("/v8/finance/chart/ABCD1?", handler.RequestedUrls[1]);
    }

    [Fact]
    public async Task FetchQuoteAsync_QuandoPrimeiroCandidatoRetornaChartResultVazio_DeveFazerFallbackParaSegundoCandidato()
    {
        var handler = new StubHttpMessageHandler(req =>
        {
            var path = req.RequestUri?.PathAndQuery ?? string.Empty;
            if (!path.Contains(".SA"))
            {
                return JsonResponse("{\"chart\":{\"result\":[]}}");
            }

            return JsonResponse(ChartJson(12.34m));
        });
        var provider = CreateProvider(handler);

        var quote = await provider.FetchQuoteAsync("BOVA");

        Assert.NotNull(quote);
        Assert.Equal(12.34m, quote.Price);
        Assert.Equal("BRL", quote.Currency);
        Assert.Equal(2, handler.RequestedUrls.Count);
        Assert.Contains("/v8/finance/chart/BOVA?", handler.RequestedUrls[0]);
        Assert.Contains("/v8/finance/chart/BOVA.SA?", handler.RequestedUrls[1]);
    }

    [Theory]
    [InlineData(HttpStatusCode.InternalServerError)]
    [InlineData(HttpStatusCode.TooManyRequests)]
    public async Task FetchQuoteAsync_QuandoPrimeiroCandidatoRetornaErroInfraOuRateLimit_NaoDeveFazerFallback(
        HttpStatusCode statusCode)
    {
        var handler = new StubHttpMessageHandler(_ => new HttpResponseMessage(statusCode));
        var provider = CreateProvider(handler);

        await Assert.ThrowsAsync<HttpRequestException>(() => provider.FetchQuoteAsync("NVDA"));
        Assert.Single(handler.RequestedUrls);
    }

    [Fact]
    public async Task FetchQuoteAsync_QuandoPrimeiroCandidatoEstouraTimeout_NaoDeveFazerFallback()
    {
        var handler = new StubHttpMessageHandler(_ => throw new TaskCanceledException("Timeout"));
        var provider = CreateProvider(handler);

        await Assert.ThrowsAsync<TaskCanceledException>(() => provider.FetchQuoteAsync("PETR4"));
        Assert.Single(handler.RequestedUrls);
    }
}
