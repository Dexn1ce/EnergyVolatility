using EnergyVolatility.Domain.Interfaces;
using EnergyVolatility.Domain.Models;

namespace EnergyVolatility.Application.Services;

public sealed class MarketDataImportService
{
    private readonly IOptionsDataImporter _optionsImporter;

    private readonly IRateCurveImporter _rateImporter;

    public MarketDataImportService(
        IOptionsDataImporter optionsImporter,
        IRateCurveImporter rateImporter)
    {
        _optionsImporter = optionsImporter;
        _rateImporter = rateImporter;
    }

    public async Task<IReadOnlyList<ImportResult>> ImportAsync(
        string optionsFile,
        string ratesFile,
        CancellationToken cancellationToken = default)
    {
        if (!File.Exists(optionsFile))
            throw new FileNotFoundException(
                "Options CSV not found.", optionsFile);

        if (!File.Exists(ratesFile))
            throw new FileNotFoundException(
                "Treasury CSV not found.", ratesFile);

        var results = new List<ImportResult>();

        var rateResult = await _rateImporter.ImportAsync(
            ratesFile,
            cancellationToken);

        results.Add(rateResult);

        var optionResult = await _optionsImporter.ImportAsync(
            optionsFile,
            cancellationToken);

        results.Add(optionResult);

        return results;
    }
}
