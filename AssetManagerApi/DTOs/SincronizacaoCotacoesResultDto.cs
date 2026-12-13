namespace AssetManagerApi.DTOs;

public sealed class SincronizacaoCotacoesResultDto
{
    public int TotalAtivos { get; set; }
    public int Atualizados { get; set; }
    public List<string> NaoEncontrados { get; set; } = [];
}
