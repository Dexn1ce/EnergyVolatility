namespace EnergyVolatility.Pricing.Models;

/// <summary>
/// Represents the result of an implied volatility calculation,
/// including numerical diagnostics and convergence information.
/// </summary>
public sealed record ImpliedVolatilityResult
{
    /// <summary>
    /// Identifier of the original market option quote.
    /// </summary>
    public long OptionQuoteId { get; init; }

    /// <summary>
    /// Name of the numerical solver used.
    /// </summary>
    public string SolverName { get; init; } = string.Empty;

    /// <summary>
    /// Calculated annualized implied volatility.
    /// Null when the solver has not successfully converged.
    /// </summary>
    public double? ImpliedVolatility { get; init; }

    /// <summary>
    /// Observed market option price used as the target.
    /// </summary>
    public double MarketOptionPrice { get; init; }

    /// <summary>
    /// Model price corresponding to the reported volatility.
    /// </summary>
    public double? ModelOptionPrice { get; init; }

    /// <summary>
    /// Signed pricing error: model price minus market price.
    /// </summary>
    public double? PricingError =>
        ModelOptionPrice.HasValue
            ? ModelOptionPrice.Value - MarketOptionPrice
            : null;

    /// <summary>
    /// Absolute difference between model and market prices.
    /// </summary>
    public double? AbsolutePricingError =>
        PricingError.HasValue
            ? Math.Abs(PricingError.Value)
            : null;

    /// <summary>
    /// Effective price tolerance used by the solver.
    /// </summary>
    public double? PriceTolerance { get; init; }

    /// <summary>
    /// Number of root-finding iterations performed.
    /// </summary>
    public int Iterations { get; init; }

    /// <summary>
    /// Number of pricing function evaluations performed.
    /// </summary>
    public int FunctionEvaluations { get; init; }

    /// <summary>
    /// Number of upper volatility bracket expansions.
    /// </summary>
    public int BracketExpansions { get; init; }

    /// <summary>
    /// Final lower volatility search bound.
    /// </summary>
    public double? LowerVolatilityBound { get; init; }

    /// <summary>
    /// Final upper volatility search bound.
    /// </summary>
    public double? UpperVolatilityBound { get; init; }

    /// <summary>
    /// Width of the final volatility search interval.
    /// </summary>
    public double? VolatilityBracketWidth =>
        LowerVolatilityBound.HasValue &&
        UpperVolatilityBound.HasValue
            ? UpperVolatilityBound.Value -
              LowerVolatilityBound.Value
            : null;

    /// <summary>
    /// Most recent volatility estimate, including failed calculations.
    /// </summary>
    public double? LastVolatilityEstimate { get; init; }

    /// <summary>
    /// Model price corresponding to the most recent estimate.
    /// </summary>
    public double? LastModelOptionPrice { get; init; }

    /// <summary>
    /// Market price validation result.
    /// </summary>
    public MarketPriceValidationResult? MarketPriceValidation
        { get; init; }

    /// <summary>
    /// Final calculation status.
    /// </summary>
    public ImpliedVolatilityStatus Status { get; init; }
        = ImpliedVolatilityStatus.NotCalculated;

    /// <summary>
    /// Explanation of an unsuccessful calculation.
    /// </summary>
    public string? FailureReason { get; init; }

    /// <summary>
    /// Indicates whether the solver successfully converged.
    /// </summary>
    public bool IsConverged =>
        Status == ImpliedVolatilityStatus.Converged;
}
