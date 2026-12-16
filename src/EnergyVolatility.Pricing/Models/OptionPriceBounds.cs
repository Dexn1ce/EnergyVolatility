namespace EnergyVolatility.Pricing.Models;

public sealed record OptionPriceBounds(
    double LowerBound,
    double UpperBound
);
