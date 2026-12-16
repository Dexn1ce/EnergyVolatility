namespace EnergyVolatility.Pricing.Models;

/// <summary>
/// Represents the outcome of an implied volatility
/// bracket search.
/// </summary>
public sealed record VolatilityBracketResult
{
    public bool IsBracketed { get; init; }

    public double MarketOptionPrice { get; init; }

    public double LowerVolatility { get; init; }

    public double UpperVolatility { get; init; }

    public double? LowerModelPrice { get; init; }

    public double? UpperModelPrice { get; init; }

    public double? LowerPricingError =>
        LowerModelPrice.HasValue
            ? LowerModelPrice.Value - MarketOptionPrice
            : null;

    public double? UpperPricingError =>
        UpperModelPrice.HasValue
            ? UpperModelPrice.Value - MarketOptionPrice
            : null;

    public double BracketWidth =>
        UpperVolatility - LowerVolatility;

    public int BracketExpansions { get; init; }

    public int FunctionEvaluations { get; init; }

    public ImpliedVolatilityStatus Status { get; init; }
        = ImpliedVolatilityStatus.NotCalculated;

    public string? FailureReason { get; init; }
}
