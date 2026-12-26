using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using AssetManagerApi.DTOs;
using AssetManagerApi.Models;

namespace AssetManagerApi.Tests;

public class ApiIntegrationTests
{
    private static async Task<HttpClient> CriarClienteAutenticadoAsync(AssetManagerApiFactory factory)
    {
        var client = factory.CreateClient();
        var loginResponse = await client.PostAsJsonAsync("/api/auth/login", new LoginRequestDto
        {
            Username = AssetManagerApiFactory.DemoUser,
            Password = AssetManagerApiFactory.DemoPassword
        });

        loginResponse.EnsureSuccessStatusCode();
        var payload = await loginResponse.Content.ReadFromJsonAsync<LoginResponseDto>();
        Assert.NotNull(payload);
        Assert.False(string.IsNullOrWhiteSpace(payload.Token));

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", payload.Token);
        return client;
    }

    [Fact]
    public async Task HealthCheck_DeveRetornar200Healthy()
    {
        using var factory = new AssetManagerApiFactory();
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync();
        Assert.Equal("Healthy", body);
    }

    [Fact]
    public async Task Ativos_SemTokenJwt_DeveRetornar401Unauthorized()
    {
        using var factory = new AssetManagerApiFactory();
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/api/ativos");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Login_ComCredenciaisInvalidas_DeveRetornar401Unauthorized()
    {
        using var factory = new AssetManagerApiFactory();
        using var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/auth/login", new LoginRequestDto
        {
            Username = AssetManagerApiFactory.DemoUser,
            Password = "senha-incorreta"
        });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Login_ComCredenciaisValidas_DeveRetornar200ComTokenJwt()
    {
        using var factory = new AssetManagerApiFactory();
        using var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/auth/login", new LoginRequestDto
        {
            Username = AssetManagerApiFactory.DemoUser,
            Password = AssetManagerApiFactory.DemoPassword
        });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<LoginResponseDto>();
        Assert.NotNull(body);
        Assert.False(string.IsNullOrWhiteSpace(body.Token));
        Assert.True(body.ExpiresAtUtc > DateTime.UtcNow);
    }

    [Fact]
    public async Task CrudCompleto_Autenticado_DeveCriarListarAtualizarERemoverAtivo()
    {
        using var factory = new AssetManagerApiFactory();
        using var client = await CriarClienteAutenticadoAsync(factory);

        // POST /api/ativos -> 201 Created
        var createResponse = await client.PostAsJsonAsync("/api/ativos", new AtivoRequestDto
        {
            Ticker = "  petr4 ",
            Nome = " Petrobras PN ",
            Tipo = " Ação ",
            PrecoAtual = 38.50m,
            Quantidade = 12.5m
        });

        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);
        Assert.NotNull(createResponse.Headers.Location);
        var criado = await createResponse.Content.ReadFromJsonAsync<Ativo>();
        Assert.NotNull(criado);
        Assert.Equal("PETR4", criado.Ticker);
        Assert.Equal("Petrobras PN", criado.Nome);
        Assert.Equal(12.5m, criado.Quantidade);

        // GET /api/ativos?tipo=Ação -> 200 OK
        var listResponse = await client.GetAsync("/api/ativos?tipo=A%C3%A7%C3%A3o");
        Assert.Equal(HttpStatusCode.OK, listResponse.StatusCode);
        var lista = await listResponse.Content.ReadFromJsonAsync<List<Ativo>>();
        Assert.NotNull(lista);
        var itemListado = Assert.Single(lista);
        Assert.Equal(12.5m, itemListado.Quantidade);

        // PUT /api/ativos/{id} -> 204 No Content
        var updateResponse = await client.PutAsJsonAsync($"/api/ativos/{criado.Id}", new AtivoRequestDto
        {
            Ticker = "PETR3",
            Nome = "Petrobras ON",
            Tipo = "Ação",
            PrecoAtual = 41.20m,
            Quantidade = 25.75m
        });
        Assert.Equal(HttpStatusCode.NoContent, updateResponse.StatusCode);

        // GET /api/ativos/{id} -> 200 OK com dados atualizados
        var getResponse = await client.GetAsync($"/api/ativos/{criado.Id}");
        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);
        var atualizado = await getResponse.Content.ReadFromJsonAsync<Ativo>();
        Assert.NotNull(atualizado);
        Assert.Equal("PETR3", atualizado.Ticker);
        Assert.Equal(41.20m, atualizado.PrecoAtual);
        Assert.Equal(25.75m, atualizado.Quantidade);

        // DELETE /api/ativos/{id} -> 204 No Content
        var deleteResponse = await client.DeleteAsync($"/api/ativos/{criado.Id}");
        Assert.Equal(HttpStatusCode.NoContent, deleteResponse.StatusCode);

        // GET após exclusão -> 404 Not Found
        var getAfterDelete = await client.GetAsync($"/api/ativos/{criado.Id}");
        Assert.Equal(HttpStatusCode.NotFound, getAfterDelete.StatusCode);
    }

    [Fact]
    public async Task CriarAtivo_ComPayloadInvalido_DeveRetornar400ComProblemDetails()
    {
        using var factory = new AssetManagerApiFactory();
        using var client = await CriarClienteAutenticadoAsync(factory);

        var response = await client.PostAsJsonAsync("/api/ativos", new AtivoRequestDto
        {
            Ticker = "",
            Nome = "",
            Tipo = "Ação",
            PrecoAtual = 0m,
            Quantidade = 0m
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);

        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.True(doc.RootElement.TryGetProperty("errors", out var errors));
        Assert.True(errors.TryGetProperty("Ticker", out _));
        Assert.True(errors.TryGetProperty("PrecoAtual", out _));
        Assert.True(errors.TryGetProperty("Quantidade", out _));
    }

    [Fact]
    public async Task CriarAtivo_ComTickerDuplicado_DeveRetornar409Conflict()
    {
        using var factory = new AssetManagerApiFactory();
        using var client = await CriarClienteAutenticadoAsync(factory);

        var first = await client.PostAsJsonAsync("/api/ativos", new AtivoRequestDto
        {
            Ticker = "VALE3",
            Nome = "Vale ON",
            Tipo = "Ação",
            PrecoAtual = 60m,
            Quantidade = 10m
        });
        Assert.Equal(HttpStatusCode.Created, first.StatusCode);

        var duplicate = await client.PostAsJsonAsync("/api/ativos", new AtivoRequestDto
        {
            Ticker = "  vale3 ",
            Nome = "Vale Duplicada",
            Tipo = "Ação",
            PrecoAtual = 61m,
            Quantidade = 5m
        });

        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);
    }

    [Fact]
    public async Task AtualizarCotacoes_QuandoQuotesDisponivel_DeveAtualizarEncontradosEReportarNaoEncontrados()
    {
        using var factory = new AssetManagerApiFactory();
        factory.QuotesClient.SetPrice("PETR4", 42.75m);
        using var client = await CriarClienteAutenticadoAsync(factory);

        var petrResponse = await client.PostAsJsonAsync("/api/ativos", new AtivoRequestDto
        {
            Ticker = "PETR4",
            Nome = "Petrobras PN",
            Tipo = "Ação",
            PrecoAtual = 38.00m,
            Quantidade = 50m
        });
        var petr = await petrResponse.Content.ReadFromJsonAsync<Ativo>();
        Assert.NotNull(petr);

        await client.PostAsJsonAsync("/api/ativos", new AtivoRequestDto
        {
            Ticker = "INEXIST99",
            Nome = "Ativo Inexistente",
            Tipo = "Ação",
            PrecoAtual = 10.00m,
            Quantidade = 2m
        });

        var syncResponse = await client.PostAsync("/api/ativos/atualizar-cotacoes", content: null);

        Assert.Equal(HttpStatusCode.OK, syncResponse.StatusCode);
        var resumo = await syncResponse.Content.ReadFromJsonAsync<SincronizacaoCotacoesResultDto>();
        Assert.NotNull(resumo);
        Assert.Equal(2, resumo.TotalAtivos);
        Assert.Equal(1, resumo.Atualizados);
        Assert.Single(resumo.NaoEncontrados, "INEXIST99");

        var petrAtualizado = await client.GetFromJsonAsync<Ativo>($"/api/ativos/{petr.Id}");
        Assert.NotNull(petrAtualizado);
        Assert.Equal(42.75m, petrAtualizado.PrecoAtual);
        Assert.Equal(50m, petrAtualizado.Quantidade);
    }

    [Fact]
    public async Task AtualizarCotacoes_QuandoQuotesIndisponivel_DeveRetornar503EPreservarPrecos()
    {
        using var factory = new AssetManagerApiFactory();
        factory.QuotesClient.SimulateUnavailable = true;
        using var client = await CriarClienteAutenticadoAsync(factory);

        var createResponse = await client.PostAsJsonAsync("/api/ativos", new AtivoRequestDto
        {
            Ticker = "ITUB4",
            Nome = "Itaú PN",
            Tipo = "Ação",
            PrecoAtual = 34.50m,
            Quantidade = 15m
        });
        var criado = await createResponse.Content.ReadFromJsonAsync<Ativo>();
        Assert.NotNull(criado);

        var syncResponse = await client.PostAsync("/api/ativos/atualizar-cotacoes", content: null);

        Assert.Equal(HttpStatusCode.ServiceUnavailable, syncResponse.StatusCode);

        var preservado = await client.GetFromJsonAsync<Ativo>($"/api/ativos/{criado.Id}");
        Assert.NotNull(preservado);
        Assert.Equal(34.50m, preservado.PrecoAtual);
        Assert.Equal(15m, preservado.Quantidade);
    }

    [Fact]
    public async Task AtualizarAtivo_ComQuantidadeNegativa_DeveRetornar400ComProblemDetails()
    {
        using var factory = new AssetManagerApiFactory();
        using var client = await CriarClienteAutenticadoAsync(factory);

        var createResponse = await client.PostAsJsonAsync("/api/ativos", new AtivoRequestDto
        {
            Ticker = "PETR4",
            Nome = "Petrobras PN",
            Tipo = "Acao",
            PrecoAtual = 38.50m,
            Quantidade = 10m
        });
        var criado = await createResponse.Content.ReadFromJsonAsync<Ativo>();
        Assert.NotNull(criado);

        var updateResponse = await client.PutAsJsonAsync($"/api/ativos/{criado.Id}", new AtivoRequestDto
        {
            Ticker = "PETR4",
            Nome = "Petrobras PN",
            Tipo = "Acao",
            PrecoAtual = 38.50m,
            Quantidade = -5m
        });

        Assert.Equal(HttpStatusCode.BadRequest, updateResponse.StatusCode);
        Assert.Equal("application/problem+json", updateResponse.Content.Headers.ContentType?.MediaType);

        using var doc = JsonDocument.Parse(await updateResponse.Content.ReadAsStringAsync());
        Assert.True(doc.RootElement.TryGetProperty("errors", out var errors));
        Assert.True(errors.TryGetProperty("Quantidade", out _));
    }

    [Fact]
    public async Task ObterAnalytics_CarteiraVazia_DeveRetornar200ComValoresZerados()
    {
        using var factory = new AssetManagerApiFactory();
        using var client = await CriarClienteAutenticadoAsync(factory);

        var response = await client.GetAsync("/api/ativos/analytics");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var resumo = await response.Content.ReadFromJsonAsync<PortfolioAnalyticsResponseDto>();
        Assert.NotNull(resumo);
        Assert.Equal(0m, resumo.ValorTotal);
        Assert.Equal(0, resumo.TotalAtivos);
        Assert.Empty(resumo.Posicoes);
        Assert.Empty(resumo.AlocacaoPorTipo);
        Assert.Null(resumo.Concentracao.MaiorPosicao);
        Assert.Equal(0m, resumo.Concentracao.IndiceHhi);
        Assert.Equal("N/A", resumo.Concentracao.Nivel);
    }

    [Fact]
    public async Task ObterAnalytics_ComAtivos_DeveRetornarResumoCalculado()
    {
        using var factory = new AssetManagerApiFactory();
        using var client = await CriarClienteAutenticadoAsync(factory);

        await client.PostAsJsonAsync("/api/ativos", new AtivoRequestDto
        {
            Ticker = "PETR4",
            Nome = "Petrobras PN",
            Tipo = "Acao",
            PrecoAtual = 38.50m,
            Quantidade = 100m
        });

        await client.PostAsJsonAsync("/api/ativos", new AtivoRequestDto
        {
            Ticker = "HGLG11",
            Nome = "CSHG Logística",
            Tipo = "FII",
            PrecoAtual = 160.00m,
            Quantidade = 10m
        });

        var response = await client.GetAsync("/api/ativos/analytics");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var resumo = await response.Content.ReadFromJsonAsync<PortfolioAnalyticsResponseDto>();
        Assert.NotNull(resumo);
        Assert.Equal(5450.00m, resumo.ValorTotal);
        Assert.Equal(2, resumo.TotalAtivos);
        Assert.Equal("PETR4", resumo.Concentracao.MaiorPosicao?.Ticker);
        Assert.Equal("Alta", resumo.Concentracao.Nivel);
        Assert.Equal(2, factory.AnalyticsClient.LastReceivedAtivos.Count);
    }

    [Fact]
    public async Task ObterAnalytics_QuandoServicoIndisponivel_DeveRetornar503ComProblemDetailsEManterCrudOperacional()
    {
        using var factory = new AssetManagerApiFactory();
        factory.AnalyticsClient.SimulateUnavailable = true;
        using var client = await CriarClienteAutenticadoAsync(factory);

        var response = await client.GetAsync("/api/ativos/analytics");

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);

        var ativosResponse = await client.GetAsync("/api/ativos");
        Assert.Equal(HttpStatusCode.OK, ativosResponse.StatusCode);
    }

    [Fact]
    public async Task ObterCotacao_QuandoEncontrada_DeveRetornar200ComCotacao()
    {
        using var factory = new AssetManagerApiFactory();
        factory.QuotesClient.SetPrice("PETR4", 38.50m);
        using var client = await CriarClienteAutenticadoAsync(factory);

        var response = await client.GetAsync("/api/ativos/cotacao/%20petr4%20");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var cotacao = await response.Content.ReadFromJsonAsync<QuoteResponseDto>();
        Assert.NotNull(cotacao);
        Assert.Equal("PETR4", cotacao.Ticker);
        Assert.Equal(38.50m, cotacao.Price);
        Assert.Equal("BRL", cotacao.Currency);
        Assert.Equal("FakeQuotesClient", cotacao.Source);
        Assert.Equal(1, factory.QuotesClient.CallCount);
    }

    [Fact]
    public async Task ObterCotacao_QuandoTickerApenasEspacos_DeveRetornar400ComProblemDetails()
    {
        using var factory = new AssetManagerApiFactory();
        using var client = await CriarClienteAutenticadoAsync(factory);

        var response = await client.GetAsync("/api/ativos/cotacao/%20%20");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        Assert.Equal(0, factory.QuotesClient.CallCount);
    }

    [Fact]
    public async Task ObterCotacao_QuandoNaoEncontrada_DeveRetornar404ComProblemDetails()
    {
        using var factory = new AssetManagerApiFactory();
        using var client = await CriarClienteAutenticadoAsync(factory);

        var response = await client.GetAsync("/api/ativos/cotacao/NAOEXISTE");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task ObterCotacao_QuandoQuotesRetornaPrecoInvalido_DeveRetornar404ComProblemDetails()
    {
        using var factory = new AssetManagerApiFactory();
        factory.QuotesClient.SetPrice("ZERO1", 0m);
        using var client = await CriarClienteAutenticadoAsync(factory);

        var response = await client.GetAsync("/api/ativos/cotacao/ZERO1");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task ObterCotacao_QuandoQuotesIndisponivel_DeveRetornar503ComProblemDetails()
    {
        using var factory = new AssetManagerApiFactory();
        factory.QuotesClient.SimulateUnavailable = true;
        using var client = await CriarClienteAutenticadoAsync(factory);

        var response = await client.GetAsync("/api/ativos/cotacao/PETR4");

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task CriarAtivo_SemPrecoAtual_DeveObterCotacaoAutomaticamenteERetornar201()
    {
        using var factory = new AssetManagerApiFactory();
        factory.QuotesClient.SetPrice("PETR4", 38.50m);
        using var client = await CriarClienteAutenticadoAsync(factory);

        var response = await client.PostAsJsonAsync("/api/ativos", new CriarAtivoRequestDto
        {
            Ticker = " petr4 ",
            Nome = "Petrobras PN",
            Tipo = "Acao",
            PrecoAtual = null,
            Quantidade = 100m
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var criado = await response.Content.ReadFromJsonAsync<Ativo>();
        Assert.NotNull(criado);
        Assert.Equal("PETR4", criado.Ticker);
        Assert.Equal(38.50m, criado.PrecoAtual);
        Assert.Equal(100m, criado.Quantidade);
        Assert.Equal(1, factory.QuotesClient.CallCount);
    }

    [Fact]
    public async Task CriarAtivo_ComPrecoManual_NaoDeveChamarQuotesClientMesmoSeIndisponivel()
    {
        using var factory = new AssetManagerApiFactory();
        factory.QuotesClient.SimulateUnavailable = true;
        using var client = await CriarClienteAutenticadoAsync(factory);

        var response = await client.PostAsJsonAsync("/api/ativos", new CriarAtivoRequestDto
        {
            Ticker = "CDB-INTER",
            Nome = "CDB Liquidez Diária",
            Tipo = "RendaFixa",
            PrecoAtual = 1000.00m,
            Quantidade = 1m
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var criado = await response.Content.ReadFromJsonAsync<Ativo>();
        Assert.NotNull(criado);
        Assert.Equal(1000.00m, criado.PrecoAtual);
        Assert.Equal(0, factory.QuotesClient.CallCount);
    }

    [Fact]
    public async Task CriarAtivo_ComPrecoManualZeroOuNegativo_DeveRetornar400SemChamarQuotesClient()
    {
        using var factory = new AssetManagerApiFactory();
        factory.QuotesClient.SetPrice("PETR4", 38.50m);
        using var client = await CriarClienteAutenticadoAsync(factory);

        var response = await client.PostAsJsonAsync("/api/ativos", new CriarAtivoRequestDto
        {
            Ticker = "PETR4",
            Nome = "Petrobras PN",
            Tipo = "Acao",
            PrecoAtual = -10m,
            Quantidade = 10m
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        Assert.Equal(0, factory.QuotesClient.CallCount);
    }

    [Fact]
    public async Task CriarAtivo_SemPrecoAtualETickerDuplicado_DeveRetornar409SemChamarQuotesClient()
    {
        using var factory = new AssetManagerApiFactory();
        factory.QuotesClient.SetPrice("VALE3", 62.10m);
        using var client = await CriarClienteAutenticadoAsync(factory);

        var first = await client.PostAsJsonAsync("/api/ativos", new CriarAtivoRequestDto
        {
            Ticker = "VALE3",
            Nome = "Vale ON",
            Tipo = "Acao",
            PrecoAtual = 60.00m,
            Quantidade = 10m
        });
        Assert.Equal(HttpStatusCode.Created, first.StatusCode);

        var duplicate = await client.PostAsJsonAsync("/api/ativos", new CriarAtivoRequestDto
        {
            Ticker = " vale3 ",
            Nome = "Vale Duplicada",
            Tipo = "Acao",
            PrecoAtual = null,
            Quantidade = 5m
        });

        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);
        Assert.Equal(0, factory.QuotesClient.CallCount);
    }

    [Fact]
    public async Task CriarAtivo_SemPrecoAtualETickerNaoEncontradoNaQuotesApi_DeveRetornar422ENaoPersistir()
    {
        using var factory = new AssetManagerApiFactory();
        using var client = await CriarClienteAutenticadoAsync(factory);

        var response = await client.PostAsJsonAsync("/api/ativos", new CriarAtivoRequestDto
        {
            Ticker = "INVALIDO99",
            Nome = "Ativo Inexistente",
            Tipo = "Acao",
            PrecoAtual = null,
            Quantidade = 10m
        });

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);

        var lista = await client.GetFromJsonAsync<List<Ativo>>("/api/ativos");
        Assert.NotNull(lista);
        Assert.Empty(lista);
    }

    [Fact]
    public async Task CriarAtivo_SemPrecoAtualEQuotesRetornaPrecoZero_DeveRetornar422ENaoPersistir()
    {
        using var factory = new AssetManagerApiFactory();
        factory.QuotesClient.SetPrice("ZERO1", 0m);
        using var client = await CriarClienteAutenticadoAsync(factory);

        var response = await client.PostAsJsonAsync("/api/ativos", new CriarAtivoRequestDto
        {
            Ticker = "ZERO1",
            Nome = "Ativo Zero",
            Tipo = "Acao",
            PrecoAtual = null,
            Quantidade = 10m
        });

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);

        var lista = await client.GetFromJsonAsync<List<Ativo>>("/api/ativos");
        Assert.NotNull(lista);
        Assert.Empty(lista);
    }

    [Fact]
    public async Task CriarAtivo_SemPrecoAtualEQuotesIndisponivel_DeveRetornar503ENaoPersistir()
    {
        using var factory = new AssetManagerApiFactory();
        factory.QuotesClient.SimulateUnavailable = true;
        using var client = await CriarClienteAutenticadoAsync(factory);

        var response = await client.PostAsJsonAsync("/api/ativos", new CriarAtivoRequestDto
        {
            Ticker = "PETR4",
            Nome = "Petrobras PN",
            Tipo = "Acao",
            PrecoAtual = null,
            Quantidade = 10m
        });

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);

        var lista = await client.GetFromJsonAsync<List<Ativo>>("/api/ativos");
        Assert.NotNull(lista);
        Assert.Empty(lista);
    }

    [Fact]
    public async Task AtualizarAtivo_ComPrecoZero_DeveRetornar400SemChamarQuotesClient()
    {
        using var factory = new AssetManagerApiFactory();
        factory.QuotesClient.SetPrice("PETR4", 38.50m);
        using var client = await CriarClienteAutenticadoAsync(factory);

        var createResponse = await client.PostAsJsonAsync("/api/ativos", new CriarAtivoRequestDto
        {
            Ticker = "PETR4",
            Nome = "Petrobras PN",
            Tipo = "Acao",
            PrecoAtual = 38.50m,
            Quantidade = 10m
        });
        var criado = await createResponse.Content.ReadFromJsonAsync<Ativo>();
        Assert.NotNull(criado);

        var updateResponse = await client.PutAsJsonAsync($"/api/ativos/{criado.Id}", new AtivoRequestDto
        {
            Ticker = "PETR4",
            Nome = "Petrobras PN",
            Tipo = "Acao",
            PrecoAtual = 0m,
            Quantidade = 10m
        });

        Assert.Equal(HttpStatusCode.BadRequest, updateResponse.StatusCode);
        Assert.Equal(0, factory.QuotesClient.CallCount);
    }

    [Fact]
    public async Task ObterCotacao_AtivoInternacionalConvertido_DeveRetornar200ComMetadadosCambiais()
    {
        using var factory = new AssetManagerApiFactory();
        factory.QuotesClient.SetQuote("NVDA", new QuoteResponseDto
        {
            Ticker = "NVDA",
            Price = 1044.00m,
            Currency = "BRL",
            Source = "YahooFinance",
            UpdatedAtUtc = DateTime.UtcNow,
            OriginalPrice = 180.00m,
            OriginalCurrency = "USD",
            ExchangeRate = 5.8000m
        });
        using var client = await CriarClienteAutenticadoAsync(factory);

        var response = await client.GetAsync("/api/ativos/cotacao/NVDA");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var cotacao = await response.Content.ReadFromJsonAsync<QuoteResponseDto>();
        Assert.NotNull(cotacao);
        Assert.Equal("NVDA", cotacao.Ticker);
        Assert.Equal(1044.00m, cotacao.Price);
        Assert.Equal("BRL", cotacao.Currency);
        Assert.Equal(180.00m, cotacao.OriginalPrice);
        Assert.Equal("USD", cotacao.OriginalCurrency);
        Assert.Equal(5.8000m, cotacao.ExchangeRate);
    }

    [Fact]
    public async Task CriarAtivo_InternacionalSemPrecoAtual_DevePersistirValorConvertidoEmBrl()
    {
        using var factory = new AssetManagerApiFactory();
        factory.QuotesClient.SetQuote("NVDA", new QuoteResponseDto
        {
            Ticker = "NVDA",
            Price = 1044.00m,
            Currency = "BRL",
            Source = "YahooFinance",
            UpdatedAtUtc = DateTime.UtcNow,
            OriginalPrice = 180.00m,
            OriginalCurrency = "USD",
            ExchangeRate = 5.8000m
        });
        using var client = await CriarClienteAutenticadoAsync(factory);

        var response = await client.PostAsJsonAsync("/api/ativos", new CriarAtivoRequestDto
        {
            Ticker = "NVDA",
            Nome = "NVIDIA Corp",
            Tipo = "Acao",
            PrecoAtual = null,
            Quantidade = 2m
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var criado = await response.Content.ReadFromJsonAsync<Ativo>();
        Assert.NotNull(criado);
        Assert.Equal("NVDA", criado.Ticker);
        Assert.Equal(1044.00m, criado.PrecoAtual);
        Assert.Equal(2m, criado.Quantidade);
    }

    [Fact]
    public async Task AtualizarCotacoes_CarteiraMistaB3EInternacional_DeveAtualizarAmbosEmBrlECalcularAnalyticsConsistente()
    {
        using var factory = new AssetManagerApiFactory();
        factory.QuotesClient.SetPrice("PETR4", 40.00m);
        factory.QuotesClient.SetQuote("NVDA", new QuoteResponseDto
        {
            Ticker = "NVDA",
            Price = 1000.00m,
            Currency = "BRL",
            Source = "YahooFinance",
            UpdatedAtUtc = DateTime.UtcNow,
            OriginalPrice = 200.00m,
            OriginalCurrency = "USD",
            ExchangeRate = 5.0000m
        });
        using var client = await CriarClienteAutenticadoAsync(factory);

        var petrResp = await client.PostAsJsonAsync("/api/ativos", new CriarAtivoRequestDto
        {
            Ticker = "PETR4",
            Nome = "Petrobras PN",
            Tipo = "Acao",
            PrecoAtual = 35.00m,
            Quantidade = 25m
        });
        var petr = await petrResp.Content.ReadFromJsonAsync<Ativo>();
        Assert.NotNull(petr);

        var nvdaResp = await client.PostAsJsonAsync("/api/ativos", new CriarAtivoRequestDto
        {
            Ticker = "NVDA",
            Nome = "NVIDIA Corp",
            Tipo = "ETF",
            PrecoAtual = 900.00m,
            Quantidade = 1m
        });
        var nvda = await nvdaResp.Content.ReadFromJsonAsync<Ativo>();
        Assert.NotNull(nvda);

        var syncResponse = await client.PostAsync("/api/ativos/atualizar-cotacoes", content: null);

        Assert.Equal(HttpStatusCode.OK, syncResponse.StatusCode);
        var resumoSync = await syncResponse.Content.ReadFromJsonAsync<SincronizacaoCotacoesResultDto>();
        Assert.NotNull(resumoSync);
        Assert.Equal(2, resumoSync.TotalAtivos);
        Assert.Equal(2, resumoSync.Atualizados);
        Assert.Empty(resumoSync.NaoEncontrados);

        var petrAtualizado = await client.GetFromJsonAsync<Ativo>($"/api/ativos/{petr.Id}");
        var nvdaAtualizado = await client.GetFromJsonAsync<Ativo>($"/api/ativos/{nvda.Id}");
        Assert.Equal(40.00m, petrAtualizado?.PrecoAtual);
        Assert.Equal(25m, petrAtualizado?.Quantidade);
        Assert.Equal(1000.00m, nvdaAtualizado?.PrecoAtual);
        Assert.Equal(1m, nvdaAtualizado?.Quantidade);

        var analyticsResponse = await client.GetAsync("/api/ativos/analytics");
        Assert.Equal(HttpStatusCode.OK, analyticsResponse.StatusCode);
        var analytics = await analyticsResponse.Content.ReadFromJsonAsync<PortfolioAnalyticsResponseDto>();
        Assert.NotNull(analytics);
        Assert.Equal(2000.00m, analytics.ValorTotal);
        Assert.Equal(2, analytics.TotalAtivos);
    }

    [Fact]
    public async Task ObterCotacao_QuandoMoedaNaoBrl_DeveRetornar404ComProblemDetails()
    {
        using var factory = new AssetManagerApiFactory();
        factory.QuotesClient.SetQuote("NVDA", new QuoteResponseDto
        {
            Ticker = "NVDA",
            Price = 180.00m,
            Currency = "USD",
            Source = "YahooFinance",
            UpdatedAtUtc = DateTime.UtcNow
        });
        using var client = await CriarClienteAutenticadoAsync(factory);

        var response = await client.GetAsync("/api/ativos/cotacao/NVDA");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task CriarAtivo_SemPrecoAtualQuandoQuotesRetornaMoedaNaoBrl_DeveRetornar422ENaoPersistir()
    {
        using var factory = new AssetManagerApiFactory();
        factory.QuotesClient.SetQuote("NVDA", new QuoteResponseDto
        {
            Ticker = "NVDA",
            Price = 180.00m,
            Currency = "USD",
            Source = "YahooFinance",
            UpdatedAtUtc = DateTime.UtcNow
        });
        using var client = await CriarClienteAutenticadoAsync(factory);

        var response = await client.PostAsJsonAsync("/api/ativos", new CriarAtivoRequestDto
        {
            Ticker = "NVDA",
            Nome = "NVIDIA Corp",
            Tipo = "Acao",
            PrecoAtual = null,
            Quantidade = 5m
        });

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);

        var lista = await client.GetFromJsonAsync<List<Ativo>>("/api/ativos");
        Assert.NotNull(lista);
        Assert.Empty(lista);
    }

    [Fact]
    public async Task AtualizarCotacoes_QuandoQuotesRetornaMoedaNaoBrlOuPrecoInvalido_DeveRejeitarENaoPersistir()
    {
        using var factory = new AssetManagerApiFactory();
        factory.QuotesClient.SetQuote("NVDA", new QuoteResponseDto
        {
            Ticker = "NVDA",
            Price = 180.00m,
            Currency = "USD",
            Source = "YahooFinance",
            UpdatedAtUtc = DateTime.UtcNow
        });
        factory.QuotesClient.SetPrice("ZERO1", 0.00m);
        using var client = await CriarClienteAutenticadoAsync(factory);

        var nvdaResp = await client.PostAsJsonAsync("/api/ativos", new CriarAtivoRequestDto
        {
            Ticker = "NVDA",
            Nome = "NVIDIA Corp",
            Tipo = "Acao",
            PrecoAtual = 1000.00m,
            Quantidade = 2m
        });
        var nvda = await nvdaResp.Content.ReadFromJsonAsync<Ativo>();
        Assert.NotNull(nvda);

        var zeroResp = await client.PostAsJsonAsync("/api/ativos", new CriarAtivoRequestDto
        {
            Ticker = "ZERO1",
            Nome = "Zero Ativo",
            Tipo = "Acao",
            PrecoAtual = 50.00m,
            Quantidade = 1m
        });
        var zero = await zeroResp.Content.ReadFromJsonAsync<Ativo>();
        Assert.NotNull(zero);

        var syncResponse = await client.PostAsync("/api/ativos/atualizar-cotacoes", content: null);

        Assert.Equal(HttpStatusCode.OK, syncResponse.StatusCode);
        var resumo = await syncResponse.Content.ReadFromJsonAsync<SincronizacaoCotacoesResultDto>();
        Assert.NotNull(resumo);
        Assert.Equal(2, resumo.TotalAtivos);
        Assert.Equal(0, resumo.Atualizados);
        Assert.Contains("NVDA", resumo.NaoEncontrados);
        Assert.Contains("ZERO1", resumo.NaoEncontrados);

        var nvdaPreservado = await client.GetFromJsonAsync<Ativo>($"/api/ativos/{nvda.Id}");
        var zeroPreservado = await client.GetFromJsonAsync<Ativo>($"/api/ativos/{zero.Id}");
        Assert.Equal(1000.00m, nvdaPreservado?.PrecoAtual);
        Assert.Equal(50.00m, zeroPreservado?.PrecoAtual);
    }
}
