using EnergyVolatility.Domain.Entities;

namespace EnergyVolatility.Domain.Interfaces;

public interface IOptionQuoteRepository
{
    Task<IReadOnlyList<OptionQuote>> GetQuotesAsync(
        string collectionId,
        string? underlyingSymbol = null,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<string>> GetCollectionIdsAsync(
        CancellationToken cancellationToken = default);
}
