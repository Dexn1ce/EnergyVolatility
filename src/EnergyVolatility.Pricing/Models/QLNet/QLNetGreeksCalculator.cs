using EnergyVolatility.Pricing.Interfaces;
using EnergyVolatility.Pricing.Models.BlackScholes;

namespace EnergyVolatility.Pricing.Models.QLNet;

public sealed class QLNetGreeksCalculator
    : IOptionGreeksCalculator
{
    public OptionGreeks Calculate(
        BlackScholesParameters parameters)
    {
        BlackScholesInputValidator.Validate(parameters);

        if (parameters.TimeToMaturity <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(parameters.TimeToMaturity));
        }

        if (parameters.Volatility <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(parameters.Volatility));
        }

        var calculator =
            QLNetBlackScholesPricer.CreateCalculator(
                parameters);

        double spot = parameters.SpotPrice;

        double maturity = parameters.TimeToMaturity;

        var result = new OptionGreeks
        {
            Delta = calculator.delta(spot),

            Gamma = calculator.gamma(spot),

            Vega = calculator.vega(maturity),

            Theta = calculator.theta(spot, maturity),

            Rho = calculator.rho(maturity),

            DividendRho =
                calculator.dividendRho(maturity)
        };

        if (!double.IsFinite(result.Delta) ||
            !double.IsFinite(result.Gamma) ||
            !double.IsFinite(result.Vega) ||
            !double.IsFinite(result.Theta) ||
            !double.IsFinite(result.Rho) ||
            !double.IsFinite(result.DividendRho))
        {
            throw new ArithmeticException(
                "QLNet returned non-finite Greeks.");
        }

        return result;
    }

    public OptionGreeks Calculate(
        OptionPricingInput input,
        double volatility)
    {
        return Calculate(
            BlackScholesParameters.FromPricingInput(
                input, volatility));
    }
}
