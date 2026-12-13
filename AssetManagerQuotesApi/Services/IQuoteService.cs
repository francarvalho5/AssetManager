using AssetManagerQuotesApi.Models;

namespace AssetManagerQuotesApi.Services;

public interface IQuoteService
{
    Task<QuoteDto?> GetQuoteAsync(string ticker, CancellationToken cancellationToken = default);
}
