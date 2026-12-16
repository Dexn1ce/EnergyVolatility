namespace EnergyVolatility.Pricing.Models;

/// <summary>
/// Numerical configuration for implied volatility solvers.
/// </summary>
public sealed record ImpliedVolatilitySolverSettings
{
    /// <summary>
    /// Initial upper volatility search bound.
    /// A value of 1.0 represents 100% annualized volatility.
    /// </summary>
    public double InitialUpperVolatility { get; init; } = 1.0;

    /// <summary>
    /// Maximum volatility permitted during bracket expansion.
    /// </summary>
    public double MaximumVolatility { get; init; } = 10.0;

    /// <summary>
    /// Multiplicative factor used to expand the upper bound.
    /// </summary>
    public double BracketExpansionFactor { get; init; } = 2.0;

    /// <summary>
    /// Absolute tolerance for option pricing errors.
    /// </summary>
    public double AbsolutePriceTolerance { get; init; } = 1e-10;

    /// <summary>
    /// Relative tolerance for option pricing errors.
    /// </summary>
    public double RelativePriceTolerance { get; init; } = 1e-10;

    /// <summary>
    /// Absolute tolerance for the volatility search interval.
    /// </summary>
    public double VolatilityTolerance { get; init; } = 1e-8;

    /// <summary>
    /// Maximum number of root-finding iterations.
    /// </summary>
    public int MaximumIterations { get; init; } = 200;

    /// <summary>
    /// Validates the numerical configuration.
    /// </summary>
    public void Validate()
    {
        if (!double.IsFinite(InitialUpperVolatility) ||
            InitialUpperVolatility <= 0.0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(InitialUpperVolatility),
                "Initial upper volatility must be finite and positive.");
        }

        if (!double.IsFinite(MaximumVolatility) ||
            MaximumVolatility < InitialUpperVolatility)
        {
            throw new ArgumentOutOfRangeException(
                nameof(MaximumVolatility),
                "Maximum volatility must be finite and at least the initial upper volatility.");
        }

        if (!double.IsFinite(BracketExpansionFactor) ||
            BracketExpansionFactor <= 1.0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(BracketExpansionFactor),
                "Bracket expansion factor must be finite and greater than one.");
        }

        if (!double.IsFinite(AbsolutePriceTolerance) ||
            AbsolutePriceTolerance < 0.0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(AbsolutePriceTolerance),
                "Absolute price tolerance must be finite and non-negative.");
        }

        if (!double.IsFinite(RelativePriceTolerance) ||
            RelativePriceTolerance < 0.0 ||
            RelativePriceTolerance >= 1.0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(RelativePriceTolerance),
                "Relative price tolerance must be finite and between zero and one.");
        }

        if (AbsolutePriceTolerance == 0.0 &&
            RelativePriceTolerance == 0.0)
        {
            throw new ArgumentException(
                "At least one price tolerance must be positive.");
        }

        if (!double.IsFinite(VolatilityTolerance) ||
            VolatilityTolerance <= 0.0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(VolatilityTolerance),
                "Volatility tolerance must be finite and positive.");
        }

        if (MaximumIterations <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(MaximumIterations),
                "Maximum iterations must be positive.");
        }
    }

    /// <summary>
    /// Calculates the effective price tolerance for a
    /// given market option price.
    /// </summary>
    public double GetPriceTolerance(double marketOptionPrice)
    {
        if (!double.IsFinite(marketOptionPrice) ||
            marketOptionPrice < 0.0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(marketOptionPrice),
                "Market option price must be finite and non-negative.");
        }

        return AbsolutePriceTolerance +
               RelativePriceTolerance * Math.Abs(marketOptionPrice);
    }
}
