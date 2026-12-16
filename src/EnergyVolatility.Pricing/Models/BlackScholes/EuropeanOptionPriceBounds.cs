using EnergyVolatility.Pricing.Models;

namespace EnergyVolatility.Pricing.Models.BlackScholes;

public static class EuropeanOptionPriceBounds
{
    public static OptionPriceBounds Calculate(
        string optionType,
        double spotPrice,
        double strikePrice,
        double riskFreeRate,
        double dividendYield,
        double timeToMaturity)
    {
        ArgumentNullException.ThrowIfNull(optionType);

        if (!double.IsFinite(spotPrice) || spotPrice <= 0)
            throw new ArgumentOutOfRangeException(
                nameof(spotPrice));

        if (!double.IsFinite(strikePrice) || strikePrice <= 0)
            throw new ArgumentOutOfRangeException(
                nameof(strikePrice));

        if (!double.IsFinite(riskFreeRate))
            throw new ArgumentOutOfRangeException(
                nameof(riskFreeRate));

        if (!double.IsFinite(dividendYield))
            throw new ArgumentOutOfRangeException(
                nameof(dividendYield));

        if (!double.IsFinite(timeToMaturity) ||
            timeToMaturity < 0)
            throw new ArgumentOutOfRangeException(
                nameof(timeToMaturity));

        string type = optionType.Trim().ToUpperInvariant();

        if (type != "CALL" && type != "PUT")
            throw new ArgumentException(
                "Option type must be Call or Put.",
                nameof(optionType));

        // At expiration, the option value equals its payoff.
        if (timeToMaturity == 0)
        {
            double payoff = type == "CALL"
                ? Math.Max(spotPrice - strikePrice, 0.0)
                : Math.Max(strikePrice - spotPrice, 0.0);

            return new OptionPriceBounds(payoff, payoff);
        }

        double discountedSpot =
            spotPrice *
            Math.Exp(-dividendYield * timeToMaturity);

        double discountedStrike =
            strikePrice *
            Math.Exp(-riskFreeRate * timeToMaturity);

        if (!double.IsFinite(discountedSpot) ||
            !double.IsFinite(discountedStrike) ||
            discountedSpot <= 0 ||
            discountedStrike <= 0)
        {
            throw new ArithmeticException(
                "Discounted prices are outside the numerical range.");
        }

        return type == "CALL"
            ? new OptionPriceBounds(
                Math.Max(discountedSpot - discountedStrike, 0.0),
                discountedSpot)
            : new OptionPriceBounds(
                Math.Max(discountedStrike - discountedSpot, 0.0),
                discountedStrike);
    }

    public static OptionPriceValidationResult Validate(
        string optionType,
        double spotPrice,
        double strikePrice,
        double riskFreeRate,
        double dividendYield,
        double timeToMaturity,
        double marketPrice,
        double tolerance = 1e-8)
    {
        if (!double.IsFinite(tolerance) || tolerance < 0)
            throw new ArgumentOutOfRangeException(
                nameof(tolerance));

        OptionPriceBounds bounds = Calculate(
            optionType,
            spotPrice,
            strikePrice,
            riskFreeRate,
            dividendYield,
            timeToMaturity);

        string? failureReason = null;

        if (!double.IsFinite(marketPrice) || marketPrice < 0)
        {
            failureReason = "InvalidMarketPrice";
        }
        else if (marketPrice < bounds.LowerBound - tolerance)
        {
            failureReason = "BelowLowerPriceBound";
        }
        else if (marketPrice > bounds.UpperBound + tolerance)
        {
            failureReason = "AboveUpperPriceBound";
        }

        return new OptionPriceValidationResult
        {
            IsValid = failureReason is null,
            MarketPrice = marketPrice,
            LowerBound = bounds.LowerBound,
            UpperBound = bounds.UpperBound,
            FailureReason = failureReason
        };
    }

    public static OptionPriceValidationResult Validate(
        OptionPricingInput input,
        double tolerance = 1e-8)
    {
        ArgumentNullException.ThrowIfNull(input);

        return Validate(
            input.OptionType,
            input.SpotPrice,
            input.StrikePrice,
            input.RiskFreeRate,
            input.DividendYield,
            input.TimeToMaturity,
            input.MarketOptionPrice,
            tolerance);
    }
}
