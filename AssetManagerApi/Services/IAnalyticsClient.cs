using AssetManagerApi.DTOs;
using AssetManagerApi.Models;

namespace AssetManagerApi.Services;

public sealed class AnalyticsServiceUnavailableException : Exception
{
    public AnalyticsServiceUnavailableException(string message, Exception? innerException = null)
        : base(message, innerException)
    {
    }
}

public interface IAnalyticsClient
{
    Task<PortfolioAnalyticsResponseDto> CalcularAnalyticsAsync(
        IEnumerable<Ativo> ativos,
        CancellationToken cancellationToken = default);
}
