namespace AssetManagerApi.Models;

public class Ativo
{
    public int Id { get; set; }
    public string Ticker { get; set; } = string.Empty;
    public string Nome { get; set; } = string.Empty;
    public string Tipo { get; set; } = string.Empty;
    public decimal PrecoAtual { get; set; }
    public decimal Quantidade { get; set; } = 1m;
}
