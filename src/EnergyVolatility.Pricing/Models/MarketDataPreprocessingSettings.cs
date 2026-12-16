namespace EnergyVolatility.Pricing.Models;

public sealed class MarketDataPreprocessingSettings
{
    public QuoteFilterSettings QuoteFilterSettings
        { get; init; } = QuoteFilterPresets.Standard;

    public double DefaultDividendYield
        { get; init; } = 0.0;

    public IReadOnlyDictionary<string, double>
        DividendYieldOverrides { get; init; }
            = new Dictionary<string, double>(
                StringComparer.OrdinalIgnoreCase);
}
