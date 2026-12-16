using EnergyVolatility.Pricing.Interfaces;
using EnergyVolatility.Pricing.Models;

namespace EnergyVolatility.Pricing.Solvers;

/// <summary>
/// Establishes a volatility interval containing the root
/// of the implied volatility objective function.
/// </summary>
public sealed class VolatilityBracketFinder
{
    private readonly IOptionPricer _pricer;

    private readonly ImpliedVolatilitySolverSettings _settings;

    public VolatilityBracketFinder(
        IOptionPricer pricer,
        ImpliedVolatilitySolverSettings? settings = null)
    {
        ArgumentNullException.ThrowIfNull(pricer);

        _pricer = pricer;

        _settings = settings ??
            new ImpliedVolatilitySolverSettings();

        _settings.Validate();
    }

    /// <summary>
    /// Finds a volatility bracket for a prevalidated
    /// market option price.
    /// </summary>
    public VolatilityBracketResult Find(
        OptionPricingInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        double marketPrice = input.MarketOptionPrice;

        double lower = 0.0;
        double upper = _settings.InitialUpperVolatility;

        double? lowerPrice = null;
        double? upperPrice = null;

        int expansions = 0;
        int evaluations = 0;

        VolatilityBracketResult CreateResult(
            bool isBracketed,
            ImpliedVolatilityStatus status,
            string? failureReason = null)
        {
            return new VolatilityBracketResult
            {
                IsBracketed = isBracketed,

                MarketOptionPrice = marketPrice,

                LowerVolatility = lower,
                UpperVolatility = upper,

                LowerModelPrice = lowerPrice,
                UpperModelPrice = upperPrice,

                BracketExpansions = expansions,
                FunctionEvaluations = evaluations,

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
                    "The pricing function returned an invalid price.");
            }

            return price;
        }

        if (!double.IsFinite(marketPrice) ||
            marketPrice <= 0.0)
        {
            return CreateResult(
                false,
                ImpliedVolatilityStatus.InvalidMarketPrice,
                "Market option price must be finite and positive.");
        }

        if (!double.IsFinite(input.TimeToMaturity) ||
            input.TimeToMaturity <= 0.0)
        {
            return CreateResult(
                false,
                ImpliedVolatilityStatus.InvalidInput,
                "Time to maturity must be finite and positive.");
        }

        try
        {
            lowerPrice = EvaluatePrice(lower);

            if (lowerPrice.Value >= marketPrice)
            {
                return CreateResult(
                    false,
                    ImpliedVolatilityStatus.InvalidMarketPrice,
                    "Market price does not exceed the zero-volatility price.");
            }

            upperPrice = EvaluatePrice(upper);

            while (upperPrice.Value < marketPrice)
            {
                if (upper >= _settings.MaximumVolatility)
                {
                    return CreateResult(
                        false,
                        ImpliedVolatilityStatus.BracketNotFound,
                        "Root could not be bracketed within the maximum volatility.");
                }

                if (expansions >= _settings.MaximumIterations)
                {
                    return CreateResult(
                        false,
                        ImpliedVolatilityStatus.BracketNotFound,
                        "Maximum bracket expansion allowance reached.");
                }

                double nextUpper = Math.Min(
                    upper * _settings.BracketExpansionFactor,
                    _settings.MaximumVolatility);

                if (nextUpper <= upper)
                {
                    return CreateResult(
                        false,
                        ImpliedVolatilityStatus.NumericalPrecisionLimit,
                        "Upper volatility bound cannot be expanded further.");
                }

                upper = nextUpper;

                expansions++;

                upperPrice = null;
                upperPrice = EvaluatePrice(upper);
            }

            return CreateResult(
                true,
                ImpliedVolatilityStatus.NotCalculated);
        }
        catch (ArgumentException exception)
        {
            return CreateResult(
                false,
                ImpliedVolatilityStatus.InvalidInput,
                exception.Message);
        }
        catch (ArithmeticException exception)
        {
            return CreateResult(
                false,
                ImpliedVolatilityStatus.NumericalError,
                exception.Message);
        }
    }
}
