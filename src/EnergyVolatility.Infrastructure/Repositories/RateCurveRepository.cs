using EnergyVolatility.Domain.Entities;
using EnergyVolatility.Domain.Interfaces;
using EnergyVolatility.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace EnergyVolatility.Infrastructure.Repositories;

public sealed class RateCurveRepository
    : IRateCurveRepository
{
    private readonly VolatilityDbContext _db;

    public RateCurveRepository(
        VolatilityDbContext db)
    {
        _db = db;
    }

    public async Task<RateCurve?> GetLatestCurveAsync(
        DateOnly valuationDate,
        string currency = "USD",
        string curveType = "TreasuryParYield",
        CancellationToken cancellationToken = default)
    {
        return await _db.RateCurves
            .AsNoTracking()
            .Include(x => x.Points)
            .Where(x =>
                x.CurveDate <= valuationDate &&
                x.Currency == currency &&
                x.CurveType == curveType)
            .OrderByDescending(x => x.CurveDate)
            .FirstOrDefaultAsync(cancellationToken);
    }
}
