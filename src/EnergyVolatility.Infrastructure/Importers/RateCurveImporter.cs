using EnergyVolatility.Domain.Entities;
using EnergyVolatility.Domain.Interfaces;
using EnergyVolatility.Domain.Models;
using EnergyVolatility.Infrastructure.CsvModels;
using EnergyVolatility.Infrastructure.Data;
using EnergyVolatility.Infrastructure.Validation;
using Microsoft.EntityFrameworkCore;

namespace EnergyVolatility.Infrastructure.Importers;

public sealed class RateCurveImporter : IRateCurveImporter
{
    private readonly VolatilityDbContext _db;

    public RateCurveImporter(VolatilityDbContext db)
    {
        _db = db;
    }

    public async Task<ImportResult> ImportAsync(
        string filePath,
        CancellationToken cancellationToken = default)
    {
        var result = new ImportResult
        {
            SourceFile = filePath
        };

        var records =
            await CsvFileReader.ReadAsync<RateCsvRecord>(
                filePath,
                result,
                RateRecordValidator.Validate,
                cancellationToken);

        await using var transaction =
            await _db.Database.BeginTransactionAsync(
                cancellationToken);

        var existingCurves = await _db.RateCurves
            .Include(x => x.Points)
            .ToListAsync(cancellationToken);

        var curveLookup = existingCurves.ToDictionary(
            x => (x.CurveDate, x.Currency, x.CurveType));

        foreach (var group in records.GroupBy(x =>
            (x.CurveDate, x.Currency, x.CurveType)))
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (!curveLookup.TryGetValue(
                    group.Key, out var curve))
            {
                curve = new RateCurve
                {
                    CurveDate = group.Key.CurveDate,
                    Currency = group.Key.Currency,
                    CurveType = group.Key.CurveType
                };

                _db.RateCurves.Add(curve);

                curveLookup.Add(group.Key, curve);
            }

            var pointLookup = curve.Points.ToDictionary(
                x => x.Tenor);

            foreach (var record in group)
            {
                double rate = record.InterestRate!.Value;

                if (pointLookup.TryGetValue(
                        record.Tenor, out var existingPoint))
                {
                    bool unchanged =
                        existingPoint.InterestRate == rate &&
                        existingPoint.TenorInYears ==
                            record.TenorInYears;

                    if (unchanged)
                    {
                        result.SkippedRecords++;
                        continue;
                    }

                    existingPoint.InterestRate = rate;

                    existingPoint.TenorInYears =
                        record.TenorInYears;

                    result.UpdatedRecords++;

                    continue;
                }

                var point = new RatePoint
                {
                    RateCurve = curve,
                    Tenor = record.Tenor,
                    TenorInYears = record.TenorInYears,
                    InterestRate = rate
                };

                curve.Points.Add(point);

                _db.RatePoints.Add(point);

                pointLookup.Add(record.Tenor, point);

                result.InsertedRecords++;
            }
        }

        await _db.SaveChangesAsync(cancellationToken);

        await transaction.CommitAsync(cancellationToken);

        result.Complete();

        return result;
    }
}