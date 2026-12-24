using System.Net;
using System.Text;
using System.Text.Json;
using AssetManagerApi.Models;
using AssetManagerApi.Services;
using Microsoft.Extensions.Logging.Abstractions;

namespace AssetManagerApi.Tests;

public class AnalyticsHttpClientTests
{
    private sealed class StubHttpMessageHandler : HttpMessageHandler
    {
        private readonly Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> _handler;

        public StubHttpMessageHandler(
            Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> handler)
        {
            _handler = handler;
        }

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            return _handler(request, cancellationToken);
        }
    }

    [Fact]
    public async Task CalcularAnalyticsAsync_DeveEnviarPayloadCamelCaseEDesserializarResposta()
    {
        string? capturedBody = null;
        Uri? capturedUri = null;
        HttpMethod? capturedMethod = null;

        var handler = new StubHttpMessageHandler(async (request, ct) =>
        {
            capturedMethod = request.Method;
            capturedUri = request.RequestUri;
            capturedBody = await request.Content!.ReadAsStringAsync(ct);

            var responseJson = """
                {
                  "valorTotal": 3850.0,
                  "totalAtivos": 1,
                  "posicoes": [
                    {
                      "ticker": "PETR4",
                      "nome": "Petrobras PN",
                      "tipo": "Acao",
                      "precoAtual": 38.5,
                      "quantidade": 100.0,
                      "valorPosicao": 3850.0,
                      "percentualCarteira": 100.0
                    }
                  ],
                  "alocacaoPorTipo": [
                    {
                      "tipo": "Acao",
                      "valorTotal": 3850.0,
                      "percentual": 100.0,
                      "quantidadeAtivos": 1
                    }
                  ],
                  "concentracao": {
                    "maiorPosicao": {
                      "ticker": "PETR4",
                      "percentualCarteira": 100.0
                    },
                    "indiceHhi": 10000.0,
                    "nivel": "Alta"
                  }
                }
                """;

            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(responseJson, Encoding.UTF8, "application/json")
            };
        });

        using var httpClient = new HttpClient(handler)
        {
            BaseAddress = new Uri("http://analytics-api:8000/")
        };
        var client = new AnalyticsHttpClient(httpClient, NullLogger<AnalyticsHttpClient>.Instance);

        var resultado = await client.CalcularAnalyticsAsync([
            new Ativo
            {
                Id = 1,
                Ticker = "PETR4",
                Nome = "Petrobras PN",
                Tipo = "Acao",
                PrecoAtual = 38.50m,
                Quantidade = 100m
            }
        ]);

        Assert.Equal(HttpMethod.Post, capturedMethod);
        Assert.Equal("http://analytics-api:8000/api/analytics/portfolio", capturedUri?.ToString());
        Assert.NotNull(capturedBody);

        using var sentDoc = JsonDocument.Parse(capturedBody);
        var primeiroAtivo = sentDoc.RootElement.GetProperty("ativos")[0];
        Assert.Equal("PETR4", primeiroAtivo.GetProperty("ticker").GetString());
        Assert.Equal(38.50m, primeiroAtivo.GetProperty("precoAtual").GetDecimal());
        Assert.Equal(100m, primeiroAtivo.GetProperty("quantidade").GetDecimal());

        Assert.Equal(3850.0m, resultado.ValorTotal);
        Assert.Equal(1, resultado.TotalAtivos);
        Assert.Equal("PETR4", resultado.Concentracao.MaiorPosicao?.Ticker);
        Assert.Equal(10000.0m, resultado.Concentracao.IndiceHhi);
        Assert.Equal("Alta", resultado.Concentracao.Nivel);
    }

    [Fact]
    public async Task CalcularAnalyticsAsync_QuandoStatusNaoSucesso_DeveLancarAnalyticsServiceUnavailableException()
    {
        var handler = new StubHttpMessageHandler((_, _) =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.InternalServerError)));

        using var httpClient = new HttpClient(handler)
        {
            BaseAddress = new Uri("http://analytics-api:8000/")
        };
        var client = new AnalyticsHttpClient(httpClient, NullLogger<AnalyticsHttpClient>.Instance);

        await Assert.ThrowsAsync<AnalyticsServiceUnavailableException>(() =>
            client.CalcularAnalyticsAsync([]));
    }

    [Fact]
    public async Task CalcularAnalyticsAsync_QuandoTimeoutOuFalhaDeRede_DeveLancarAnalyticsServiceUnavailableException()
    {
        var handler = new StubHttpMessageHandler((_, _) =>
            throw new TaskCanceledException("Timeout simulado."));

        using var httpClient = new HttpClient(handler)
        {
            BaseAddress = new Uri("http://analytics-api:8000/")
        };
        var client = new AnalyticsHttpClient(httpClient, NullLogger<AnalyticsHttpClient>.Instance);

        await Assert.ThrowsAsync<AnalyticsServiceUnavailableException>(() =>
            client.CalcularAnalyticsAsync([]));
    }
}
