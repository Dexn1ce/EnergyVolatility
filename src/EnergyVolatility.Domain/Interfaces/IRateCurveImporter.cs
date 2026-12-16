using EnergyVolatility.Domain.Models;

namespace EnergyVolatility.Domain.Interfaces;

public interface IRateCurveImporter
{
    Task<ImportResult> ImportAsync(
        string filePath,
        CancellationToken cancellationToken = default);
}