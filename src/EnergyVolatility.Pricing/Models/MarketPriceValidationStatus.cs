namespace EnergyVolatility.Pricing.Models;

public enum MarketPriceValidationStatus
{
    Valid,
    BelowLowerBound,
    AboveUpperBound,
    AtLowerBound,
    AtUpperBound,
    InvalidMarketPrice,
    InvalidMaturity,
    DegenerateBounds
}
