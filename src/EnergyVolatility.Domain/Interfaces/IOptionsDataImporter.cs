using EnergyVolatility.Domain.Models;

namespace EnergyVolatility.Domain.Interfaces;

public interface IOptionsDataImporter
{
    Task<ImportResult> ImportAsync(
        string filePath,
        CancellationToken cancellationToken = default);
}