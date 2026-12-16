using EnergyVolatility.Domain.Entities;

namespace EnergyVolatility.Domain.Interfaces;

public interface IRateCurveRepository
{
    Task<RateCurve?> GetLatestCurveAsync(
        DateOnly valuationDate,
        string currency = "USD",
        string curveType = "TreasuryParYield",
        CancellationToken cancellationToken = default);
}
