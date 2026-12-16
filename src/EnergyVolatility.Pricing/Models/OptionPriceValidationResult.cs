namespace EnergyVolatility.Pricing.Models;

public sealed record OptionPriceValidationResult
{
    public bool IsValid { get; init; }

    public double MarketPrice { get; init; }

    public double LowerBound { get; init; }

    public double UpperBound { get; init; }

    public string? FailureReason { get; init; }
}
