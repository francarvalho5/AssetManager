using AssetManagerApi.Data;
using AssetManagerApi.DTOs;
using AssetManagerApi.Services;
using Microsoft.EntityFrameworkCore;

namespace AssetManagerApi.Tests;

public class AtivoDbServiceTests
{
    private static AppDbContext CriarContextoEmMemoria()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        return new AppDbContext(options);
    }

    [Fact]
    public void Criar_DeveNormalizarTickerEEspacosESalvarNoBanco()
    {
        using var context = CriarContextoEmMemoria();
        var service = new AtivoDbService(context);

        var criado = service.Criar(new AtivoRequestDto
        {
            Ticker = "  petr4 ",
            Nome = "  Petrobras PN  ",
            Tipo = "  Ação ",
            PrecoAtual = 38.50m,
            Quantidade = 12.5m
        });

        Assert.True(criado.Id > 0);
        Assert.Equal("PETR4", criado.Ticker);
        Assert.Equal("Petrobras PN", criado.Nome);
        Assert.Equal("Ação", criado.Tipo);
        Assert.Equal(38.50m, criado.PrecoAtual);
        Assert.Equal(12.5m, criado.Quantidade);
        Assert.Single(context.Ativos);
    }

    [Fact]
    public void ObterTodos_SemFiltro_DeveRetornarOrdenadoPorId()
    {
        using var context = CriarContextoEmMemoria();
        var service = new AtivoDbService(context);

        var primeiro = service.Criar(new AtivoRequestDto { Ticker = "VALE3", Nome = "Vale ON", Tipo = "Ação", PrecoAtual = 60m });
        var segundo = service.Criar(new AtivoRequestDto { Ticker = "HGLG11", Nome = "CSHG Logística", Tipo = "FII", PrecoAtual = 160m });

        var resultado = service.ObterTodos();

        Assert.Equal(2, resultado.Count);
        Assert.Equal(primeiro.Id, resultado[0].Id);
        Assert.Equal(segundo.Id, resultado[1].Id);
    }

    [Fact]
    public void ObterTodos_ComFiltroTipo_DeveRetornarApenasDoTipoComTrim()
    {
        using var context = CriarContextoEmMemoria();
        var service = new AtivoDbService(context);

        service.Criar(new AtivoRequestDto { Ticker = "PETR4", Nome = "Petrobras PN", Tipo = "Ação", PrecoAtual = 38m });
        service.Criar(new AtivoRequestDto { Ticker = "HGLG11", Nome = "CSHG Logística", Tipo = "FII", PrecoAtual = 160m });

        var resultado = service.ObterTodos("  FII ");

        var unico = Assert.Single(resultado);
        Assert.Equal("HGLG11", unico.Ticker);
    }

    [Fact]
    public void ObterPorId_QuandoExiste_DeveRetornarAtivo()
    {
        using var context = CriarContextoEmMemoria();
        var service = new AtivoDbService(context);
        var criado = service.Criar(new AtivoRequestDto { Ticker = "ITUB4", Nome = "Itaú PN", Tipo = "Ação", PrecoAtual = 34m });

        var encontrado = service.ObterPorId(criado.Id);

        Assert.NotNull(encontrado);
        Assert.Equal("ITUB4", encontrado.Ticker);
    }

    [Fact]
    public void ObterPorId_QuandoNaoExiste_DeveRetornarNull()
    {
        using var context = CriarContextoEmMemoria();
        var service = new AtivoDbService(context);

        var encontrado = service.ObterPorId(999);

        Assert.Null(encontrado);
    }

    [Fact]
    public void TickerExiste_DeveDetectarDuplicidadeIgnorandoMaiusculasMinusculasEEspacos()
    {
        using var context = CriarContextoEmMemoria();
        var service = new AtivoDbService(context);
        service.Criar(new AtivoRequestDto { Ticker = "PETR4", Nome = "Petrobras PN", Tipo = "Ação", PrecoAtual = 38m });

        var existe = service.TickerExiste("  petr4  ");

        Assert.True(existe);
    }

    [Fact]
    public void TickerExiste_ComIgnorarId_DevePermitirMesmoTickerNoProprioAtivo()
    {
        using var context = CriarContextoEmMemoria();
        var service = new AtivoDbService(context);
        var criado = service.Criar(new AtivoRequestDto { Ticker = "PETR4", Nome = "Petrobras PN", Tipo = "Ação", PrecoAtual = 38m });

        var existeEmOutro = service.TickerExiste("PETR4", ignorarId: criado.Id);

        Assert.False(existeEmOutro);
    }

    [Fact]
    public void TickerExiste_ComIgnorarId_DeveBloquearQuandoPertenceAOutroAtivo()
    {
        using var context = CriarContextoEmMemoria();
        var service = new AtivoDbService(context);
        service.Criar(new AtivoRequestDto { Ticker = "PETR4", Nome = "Petrobras PN", Tipo = "Ação", PrecoAtual = 38m });
        var outro = service.Criar(new AtivoRequestDto { Ticker = "VALE3", Nome = "Vale ON", Tipo = "Ação", PrecoAtual = 60m });

        var existeEmOutro = service.TickerExiste("petr4", ignorarId: outro.Id);

        Assert.True(existeEmOutro);
    }

    [Fact]
    public void Atualizar_QuandoExiste_DeveAtualizarCamposENormalizarTicker()
    {
        using var context = CriarContextoEmMemoria();
        var service = new AtivoDbService(context);
        var criado = service.Criar(new AtivoRequestDto { Ticker = "PETR4", Nome = "Petrobras PN", Tipo = "Ação", PrecoAtual = 38m, Quantidade = 10m });

        var atualizado = service.Atualizar(criado.Id, new AtivoRequestDto
        {
            Ticker = " petr3 ",
            Nome = " Petrobras ON ",
            Tipo = " Ação ",
            PrecoAtual = 41.25m,
            Quantidade = 25.5m
        });

        Assert.True(atualizado);
        var recarregado = service.ObterPorId(criado.Id);
        Assert.NotNull(recarregado);
        Assert.Equal("PETR3", recarregado.Ticker);
        Assert.Equal("Petrobras ON", recarregado.Nome);
        Assert.Equal(41.25m, recarregado.PrecoAtual);
        Assert.Equal(25.5m, recarregado.Quantidade);
    }

    [Fact]
    public void Atualizar_QuandoNaoExiste_DeveRetornarFalse()
    {
        using var context = CriarContextoEmMemoria();
        var service = new AtivoDbService(context);

        var atualizado = service.Atualizar(999, new AtivoRequestDto
        {
            Ticker = "PETR4",
            Nome = "Petrobras PN",
            Tipo = "Ação",
            PrecoAtual = 38m
        });

        Assert.False(atualizado);
    }

    [Fact]
    public void Remover_QuandoExiste_DeveExcluirERetornarTrue()
    {
        using var context = CriarContextoEmMemoria();
        var service = new AtivoDbService(context);
        var criado = service.Criar(new AtivoRequestDto { Ticker = "BBAS3", Nome = "Banco do Brasil", Tipo = "Ação", PrecoAtual = 28m });

        var removido = service.Remover(criado.Id);

        Assert.True(removido);
        Assert.Null(service.ObterPorId(criado.Id));
    }

    [Fact]
    public void Remover_QuandoNaoExiste_DeveRetornarFalse()
    {
        using var context = CriarContextoEmMemoria();
        var service = new AtivoDbService(context);

        var removido = service.Remover(999);

        Assert.False(removido);
    }
}
