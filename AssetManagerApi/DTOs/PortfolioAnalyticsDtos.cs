namespace AssetManagerApi.DTOs;

public sealed class AtivoAnalyticsItemDto
{
    public string Ticker { get; set; } = string.Empty;
    public string Nome { get; set; } = string.Empty;
    public string Tipo { get; set; } = string.Empty;
    public decimal PrecoAtual { get; set; }
    public decimal Quantidade { get; set; }
}

public sealed class PortfolioAnalyticsRequestDto
{
    public List<AtivoAnalyticsItemDto> Ativos { get; set; } = [];
}

public sealed class PosicaoAnalyticsDto
{
    public string Ticker { get; set; } = string.Empty;
    public string Nome { get; set; } = string.Empty;
    public string Tipo { get; set; } = string.Empty;
    public decimal PrecoAtual { get; set; }
    public decimal Quantidade { get; set; }
    public decimal ValorPosicao { get; set; }
    public decimal PercentualCarteira { get; set; }
}

public sealed class AlocacaoPorTipoDto
{
    public string Tipo { get; set; } = string.Empty;
    public decimal ValorTotal { get; set; }
    public decimal Percentual { get; set; }
    public int QuantidadeAtivos { get; set; }
}

public sealed class MaiorPosicaoDto
{
    public string Ticker { get; set; } = string.Empty;
    public decimal PercentualCarteira { get; set; }
}

public sealed class ConcentracaoCarteiraDto
{
    public MaiorPosicaoDto? MaiorPosicao { get; set; }
    public decimal IndiceHhi { get; set; }
    public string Nivel { get; set; } = "N/A";
}

public sealed class PortfolioAnalyticsResponseDto
{
    public decimal ValorTotal { get; set; }
    public int TotalAtivos { get; set; }
    public List<PosicaoAnalyticsDto> Posicoes { get; set; } = [];
    public List<AlocacaoPorTipoDto> AlocacaoPorTipo { get; set; } = [];
    public ConcentracaoCarteiraDto Concentracao { get; set; } = new();
}
