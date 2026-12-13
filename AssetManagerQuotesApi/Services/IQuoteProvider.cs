using AssetManagerQuotesApi.Models;

namespace AssetManagerQuotesApi.Services;

public interface IQuoteProvider
{
    Task<QuoteDto?> FetchQuoteAsync(string normalizedTicker, CancellationToken cancellationToken = default);
}
