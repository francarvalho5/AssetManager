namespace AssetManagerQuotesApi.Models;

public sealed class QuoteDto
{
    public string Ticker { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public string Currency { get; set; } = "BRL";
    public string Source { get; set; } = "YahooFinance";
    public DateTime UpdatedAtUtc { get; set; }
    public decimal? OriginalPrice { get; set; }
    public string? OriginalCurrency { get; set; }
    public decimal? ExchangeRate { get; set; }
}
