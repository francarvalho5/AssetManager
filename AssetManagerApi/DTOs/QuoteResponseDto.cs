namespace AssetManagerApi.DTOs;

public sealed class QuoteResponseDto
{
    public string Ticker { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public string Currency { get; set; } = "BRL";
    public string Source { get; set; } = string.Empty;
    public DateTime UpdatedAtUtc { get; set; }
    public decimal? OriginalPrice { get; set; }
    public string? OriginalCurrency { get; set; }
    public decimal? ExchangeRate { get; set; }
}
