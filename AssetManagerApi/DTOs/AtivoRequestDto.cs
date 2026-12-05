using System.ComponentModel.DataAnnotations;

namespace AssetManagerApi.DTOs;

public class AtivoRequestDto
{
    [Required(ErrorMessage = "O ticker é obrigatório.")]
    public string Ticker { get; set; } = string.Empty;

    [Required(ErrorMessage = "O nome é obrigatório.")]
    public string Nome { get; set; } = string.Empty;

    [Required(ErrorMessage = "O tipo é obrigatório.")]
    public string Tipo { get; set; } = string.Empty;

    [Range(0.01, double.MaxValue, ErrorMessage = "O preço deve ser maior que zero.")]
    public decimal PrecoAtual { get; set; }
}
