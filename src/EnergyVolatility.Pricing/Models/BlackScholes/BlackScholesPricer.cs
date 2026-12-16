using MathNet.Numerics.Distributions;
using EnergyVolatility.Pricing.Interfaces;

namespace EnergyVolatility.Pricing.Models.BlackScholes;

public sealed class BlackScholesPricer : IOptionPricer
{
    public double Price(BlackScholesParameters parameters)
    {
        BlackScholesInputValidator.Validate(parameters);

        string type =
            parameters.OptionType.Trim().ToUpperInvariant();

        double s = parameters.SpotPrice;
        double k = parameters.StrikePrice;
        double r = parameters.RiskFreeRate;
        double q = parameters.DividendYield;
        double t = parameters.TimeToMaturity;
        double sigma = parameters.Volatility;

        OptionPriceBounds bounds =
            EuropeanOptionPriceBounds.Calculate(
                type, s, k, r, q, t);

        // At expiration, the value equals the payoff.
        if (t == 0)
            return bounds.LowerBound;

        // At zero volatility, the terminal price
        // is deterministic under the model.
        if (sigma == 0)
            return bounds.LowerBound;

        double discountedSpot =
            s * Math.Exp(-q * t);

        double discountedStrike =
            k * Math.Exp(-r * t);

        double standardDeviation =
            sigma * Math.Sqrt(t);

        if (standardDeviation == 0)
            return bounds.LowerBound;

        if (!double.IsFinite(standardDeviation))
        {
            throw new ArithmeticException(
                "Volatility standard deviation overflow.");
        }

        double logForwardMoneyness =
            Math.Log(discountedSpot) -
            Math.Log(discountedStrike);

        double standardizedMoneyness =
            logForwardMoneyness / standardDeviation;

        double d1 =
            standardizedMoneyness +
            0.5 * standardDeviation;

        double d2 =
            standardizedMoneyness -
            0.5 * standardDeviation;

        double call;
        double put;

        // Price the forward out-of-the-money option
        // directly, then recover the other option
        // through put-call parity.
        if (discountedSpot <= discountedStrike)
        {
            call =
                discountedSpot * Normal.CDF(0, 1, d1) -
                discountedStrike * Normal.CDF(0, 1, d2);

            put =
                call + (discountedStrike - discountedSpot);
        }
        else
        {
            put =
                discountedStrike * Normal.CDF(0, 1, -d2) -
                discountedSpot * Normal.CDF(0, 1, -d1);

            call =
                put + (discountedSpot - discountedStrike);
        }

        double price = type == "CALL" ? call : put;

        if (!double.IsFinite(price))
        {
            throw new ArithmeticException(
                "Non-finite Black-Scholes price.");
        }

        // Correct only negligible floating-point
        // deviations from the theoretical bounds.
        double tolerance =
            1e-12 * Math.Max(
                1.0,
                Math.Max(discountedSpot, discountedStrike));

        if (price < bounds.LowerBound - tolerance ||
            price > bounds.UpperBound + tolerance)
        {
            throw new ArithmeticException(
                "Calculated price violates model bounds.");
        }

        return Math.Clamp(
            price,
            bounds.LowerBound,
            bounds.UpperBound);
    }

    public double Price(
        OptionPricingInput input,
        double volatility)
    {
        var parameters =
            BlackScholesParameters.FromPricingInput(
                input, volatility);

        return Price(parameters);
    }
}
