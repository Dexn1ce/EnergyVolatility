using EnergyVolatility.Pricing.Interfaces;
using EnergyVolatility.Pricing.Models;

namespace EnergyVolatility.Pricing.Solvers;

/// <summary>
/// Calculates implied volatility using adaptive bracketing
/// and the bisection root-finding algorithm.
/// </summary>
public sealed class BisectionImpliedVolatilitySolver
    : IImpliedVolatilitySolver
{
    private const string SolverName = "Bisection";

    private readonly IOptionPricer _pricer;

    private readonly IMarketOptionPriceValidator _validator;

    private readonly ImpliedVolatilitySolverSettings _settings;

    private readonly VolatilityBracketFinder _bracketFinder;

    public BisectionImpliedVolatilitySolver(
        IOptionPricer pricer,
        IMarketOptionPriceValidator validator,
        ImpliedVolatilitySolverSettings? settings = null)
    {
        ArgumentNullException.ThrowIfNull(pricer);
        ArgumentNullException.ThrowIfNull(validator);

        _pricer = pricer;
        _validator = validator;

        _settings = settings ??
            new ImpliedVolatilitySolverSettings();

        _settings.Validate();

        _bracketFinder = new VolatilityBracketFinder(
            _pricer,
            _settings);
    }

    public ImpliedVolatilityResult Solve(
        OptionPricingInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        double marketPrice = input.MarketOptionPrice;

        double? lower = null;
        double? upper = null;

        double? lastVolatility = null;
        double? lastModelPrice = null;

        double? priceTolerance = null;

        int iterations = 0;
        int evaluations = 0;
        int expansions = 0;

        MarketPriceValidationResult? validation = null;

        ImpliedVolatilityResult CreateResult(
            ImpliedVolatilityStatus status,
            string? failureReason = null)
        {
            bool converged =
                status == ImpliedVolatilityStatus.Converged;

            return new ImpliedVolatilityResult
            {
                OptionQuoteId = input.OptionQuoteId,

                SolverName = SolverName,

                MarketOptionPrice = marketPrice,

                ImpliedVolatility =
                    converged ? lastVolatility : null,

                ModelOptionPrice =
                    converged ? lastModelPrice : null,

                PriceTolerance = priceTolerance,

                Iterations = iterations,

                FunctionEvaluations = evaluations,

                BracketExpansions = expansions,

                LowerVolatilityBound = lower,

                UpperVolatilityBound = upper,

                LastVolatilityEstimate = lastVolatility,

                LastModelOptionPrice = lastModelPrice,

                MarketPriceValidation = validation,

                Status = status,

                FailureReason = failureReason
            };
        }

        double EvaluatePrice(double volatility)
        {
            var parameters =
                BlackScholesParameters.FromPricingInput(
                    input,
                    volatility);

            evaluations++;

            double price = _pricer.Price(parameters);

            if (!double.IsFinite(price) || price < 0.0)
            {
                throw new ArithmeticException(
                    "Pricing function returned an invalid price.");
            }

            return price;
        }

        try
        {
            // Step 1: Validate basic model inputs.

            if (!double.IsFinite(input.SpotPrice) ||
                input.SpotPrice <= 0.0 ||
                !double.IsFinite(input.StrikePrice) ||
                input.StrikePrice <= 0.0 ||
                !double.IsFinite(input.TimeToMaturity) ||
                input.TimeToMaturity <= 0.0 ||
                !double.IsFinite(input.RiskFreeRate) ||
                !double.IsFinite(input.DividendYield))
            {
                return CreateResult(
                    ImpliedVolatilityStatus.InvalidInput,
                    "Invalid Black-Scholes model parameters.");
            }

            if (!string.Equals(
                    input.OptionType?.Trim(),
                    "CALL",
                    StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(
                    input.OptionType?.Trim(),
                    "PUT",
                    StringComparison.OrdinalIgnoreCase))
            {
                return CreateResult(
                    ImpliedVolatilityStatus.InvalidInput,
                    "Option type must be CALL or PUT.");
            }

            // Step 2: Validate the market option price.

            validation = _validator.Validate(input);

            if (!validation.IsValidForImpliedVolatility)
            {
                return CreateResult(
                    ImpliedVolatilityStatus.InvalidMarketPrice,
                    $"Market price validation failed: {validation.Status}.");
            }

            priceTolerance =
                _settings.GetPriceTolerance(marketPrice);

            if (!double.IsFinite(priceTolerance.Value) ||
                priceTolerance.Value <= 0.0)
            {
                return CreateResult(
                    ImpliedVolatilityStatus.NumericalError,
                    "Effective price tolerance is invalid.");
            }

            // Step 3: Establish the initial volatility bracket.

            VolatilityBracketResult bracket =
                _bracketFinder.Find(input);

            lower = bracket.LowerVolatility;
            upper = bracket.UpperVolatility;

            expansions = bracket.BracketExpansions;
            evaluations = bracket.FunctionEvaluations;

            if (bracket.UpperModelPrice.HasValue)
            {
                lastVolatility = upper;
                lastModelPrice = bracket.UpperModelPrice;
            }
            else if (bracket.LowerModelPrice.HasValue)
            {
                lastVolatility = lower;
                lastModelPrice = bracket.LowerModelPrice;
            }

            if (!bracket.IsBracketed)
            {
                return CreateResult(
                    bracket.Status,
                    bracket.FailureReason);
            }

            double lo = bracket.LowerVolatility;
            double hi = bracket.UpperVolatility;

            double loPrice = bracket.LowerModelPrice!.Value;
            double hiPrice = bracket.UpperModelPrice!.Value;

            // Step 4: Perform bisection iterations.

            for (int i = 0;
                 i < _settings.MaximumIterations;
                 i++)
            {
                double width = hi - lo;

                double mid = lo + width / 2.0;

                // Detect floating-point stagnation.

                if (mid <= lo || mid >= hi)
                {
                    double loError =
                        Math.Abs(loPrice - marketPrice);

                    double hiError =
                        Math.Abs(hiPrice - marketPrice);

                    bool useLower =
                        lo > 0.0 && loError <= hiError;

                    lastVolatility = useLower ? lo : hi;

                    lastModelPrice =
                        useLower ? loPrice : hiPrice;

                    double endpointError =
                        Math.Abs(
                            lastModelPrice.Value - marketPrice);

                    if (width <= _settings.VolatilityTolerance &&
                        endpointError <= priceTolerance.Value)
                    {
                        return CreateResult(
                            ImpliedVolatilityStatus.Converged);
                    }

                    return CreateResult(
                        ImpliedVolatilityStatus.NumericalPrecisionLimit,
                        "Floating-point precision prevents further bracket refinement.");
                }

                iterations++;

                double modelPrice = EvaluatePrice(mid);

                lastVolatility = mid;
                lastModelPrice = modelPrice;

                double error = modelPrice - marketPrice;

                bool priceConverged =
                    Math.Abs(error) <= priceTolerance.Value;

                bool volatilityConverged =
                    width <= _settings.VolatilityTolerance;

                // Require both convergence criteria.

                if (priceConverged && volatilityConverged)
                {
                    return CreateResult(
                        ImpliedVolatilityStatus.Converged);
                }

                // Step 5: Update the bracket.

                if (error < 0.0)
                {
                    lo = mid;
                    loPrice = modelPrice;
                }
                else
                {
                    hi = mid;
                    hiPrice = modelPrice;
                }

                lower = lo;
                upper = hi;
            }

            // Step 6: Iteration limit reached.

            return CreateResult(
                ImpliedVolatilityStatus.MaximumIterationsReached,
                "Maximum bisection iterations reached before convergence.");
        }
        catch (ArgumentException exception)
        {
            return CreateResult(
                ImpliedVolatilityStatus.InvalidInput,
                exception.Message);
        }
        catch (ArithmeticException exception)
        {
            return CreateResult(
                ImpliedVolatilityStatus.NumericalError,
                exception.Message);
        }
    }
}
