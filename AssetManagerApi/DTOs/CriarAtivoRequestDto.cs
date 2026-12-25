using System.ComponentModel.DataAnnotations;

namespace AssetManagerApi.DTOs;

public class CriarAtivoRequestDto
{
    [Required(ErrorMessage = "O ticker é obrigatório.")]
    public string Ticker { get; set; } = string.Empty;

    [Required(ErrorMessage = "O nome é obrigatório.")]
    public string Nome { get; set; } = string.Empty;

    [Required(ErrorMessage = "O tipo é obrigatório.")]
    public string Tipo { get; set; } = string.Empty;

    [Range(0.01, double.MaxValue, ErrorMessage = "O preço deve ser maior que zero.")]
    public decimal? PrecoAtual { get; set; }

    [Range(0.0001, double.MaxValue, ErrorMessage = "A quantidade deve ser maior ou igual a 0,0001.")]
    public decimal Quantidade { get; set; }
}
