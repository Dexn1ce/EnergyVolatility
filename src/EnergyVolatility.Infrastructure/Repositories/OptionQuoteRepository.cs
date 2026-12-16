using EnergyVolatility.Domain.Entities;
using EnergyVolatility.Domain.Interfaces;
using EnergyVolatility.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace EnergyVolatility.Infrastructure.Repositories;

public sealed class OptionQuoteRepository
    : IOptionQuoteRepository
{
    private readonly VolatilityDbContext _db;

    public OptionQuoteRepository(
        VolatilityDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<OptionQuote>>
        GetQuotesAsync(
            string collectionId,
            string? underlyingSymbol = null,
            CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(
            collectionId);

        var query = _db.OptionQuotes
            .AsNoTracking()
            .Include(x => x.OptionContract)
                .ThenInclude(x => x.Underlying)
            .Include(x => x.MarketSnapshot)
            .Where(x =>
                x.MarketSnapshot.CollectionId ==
                    collectionId);

        if (!string.IsNullOrWhiteSpace(underlyingSymbol))
        {
            string symbol = underlyingSymbol
                .Trim()
                .ToUpperInvariant();

            query = query.Where(x =>
                x.OptionContract.Underlying.Symbol ==
                    symbol);
        }

        return await query
            .OrderBy(x =>
                x.OptionContract.Underlying.Symbol)
            .ThenBy(x =>
                x.OptionContract.ExpirationDate)
            .ThenBy(x =>
                x.OptionContract.StrikePrice)
            .ThenBy(x =>
                x.OptionContract.OptionType)
            .ThenBy(x => x.Id)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<string>>
        GetCollectionIdsAsync(
            CancellationToken cancellationToken = default)
    {
        return await _db.MarketSnapshots
            .AsNoTracking()
            .Select(x => x.CollectionId)
            .Distinct()
            .OrderByDescending(x => x)
            .ToListAsync(cancellationToken);
    }
}
