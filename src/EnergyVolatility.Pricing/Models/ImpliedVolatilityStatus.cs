namespace EnergyVolatility.Pricing.Models;

/// <summary>
/// Represents the outcome of an implied volatility calculation.
/// </summary>
public enum ImpliedVolatilityStatus
{
    NotCalculated = 0,

    Converged,

    InvalidInput,

    InvalidMarketPrice,

    BracketNotFound,

    MaximumIterationsReached,

    NumericalError,

    NumericalPrecisionLimit
}
