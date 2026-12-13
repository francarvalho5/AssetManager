using AssetManagerApi.DTOs;

namespace AssetManagerApi.Services;

public sealed class QuotesServiceUnavailableException : Exception
{
    public QuotesServiceUnavailableException(string message, Exception? innerException = null)
        : base(message, innerException)
    {
    }
}

public interface IQuotesClient
{
    Task<QuoteResponseDto?> ObterCotacaoAsync(string ticker, CancellationToken cancellationToken = default);
}
