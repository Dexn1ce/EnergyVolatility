namespace EnergyVolatility.Pricing.Models;

public sealed class QuoteFilterSettings
{
    public double MinimumBid { get; init; } = 0.01;

    public double MinimumMidpoint { get; init; } = 0.05;

    public double MaximumRelativeSpread { get; init; } = 0.50;

    public double MinimumTimeToMaturity { get; init; }
        = 1.0 / 365.0;

    public double MaximumTimeToMaturity { get; init; }
        = 3.0;

    public long? MinimumVolume { get; init; }

    public long? MinimumOpenInterest { get; init; }
}
