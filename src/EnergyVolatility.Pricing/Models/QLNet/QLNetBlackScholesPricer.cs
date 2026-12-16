using QLNet;
using EnergyVolatility.Pricing.Interfaces;
using EnergyVolatility.Pricing.Models.BlackScholes;

namespace EnergyVolatility.Pricing.Models.QLNet;

public sealed class QLNetBlackScholesPricer : IOptionPricer
{
    public double Price(BlackScholesParameters parameters)
    {
        BlackScholesInputValidator.Validate(parameters);

        double s = parameters.SpotPrice;
        double k = parameters.StrikePrice;
        double r = parameters.RiskFreeRate;
        double q = parameters.DividendYield;
        double t = parameters.TimeToMaturity;
        double sigma = parameters.Volatility;

        // Explicit boundary conditions.
        if (t == 0 || sigma == 0)
        {
            return EuropeanOptionPriceBounds.Calculate(
                parameters.OptionType,
                s, k, r, q, t).LowerBound;
        }

        BlackCalculator calculator =
            CreateCalculator(parameters);

        double price = calculator.value();

        if (!double.IsFinite(price))
        {
            throw new ArithmeticException(
                "QLNet returned a non-finite option price.");
        }

        return price;
    }

    public double Price(
        OptionPricingInput input,
        double volatility)
    {
        return Price(
            BlackScholesParameters.FromPricingInput(
                input, volatility));
    }

    internal static BlackCalculator CreateCalculator(
        BlackScholesParameters parameters)
    {
        bool isCall = parameters.OptionType
            .Trim()
            .Equals(
                "Call",
                StringComparison.OrdinalIgnoreCase);

        Option.Type optionType = isCall
            ? Option.Type.Call
            : Option.Type.Put;

        double forward =
            parameters.SpotPrice *
            Math.Exp(
                (parameters.RiskFreeRate -
                 parameters.DividendYield) *
                parameters.TimeToMaturity);

        double discount =
            Math.Exp(
                -parameters.RiskFreeRate *
                parameters.TimeToMaturity);

        double standardDeviation =
            parameters.Volatility *
            Math.Sqrt(parameters.TimeToMaturity);

        if (!double.IsFinite(forward) || forward <= 0 ||
            !double.IsFinite(discount) || discount <= 0 ||
            !double.IsFinite(standardDeviation) ||
            standardDeviation <= 0)
        {
            throw new ArithmeticException(
                "Invalid QLNet pricing parameters.");
        }

        var payoff = new PlainVanillaPayoff(
            optionType,
            parameters.StrikePrice);

        return new BlackCalculator(
            payoff,
            forward,
            standardDeviation,
            discount);
    }
}
