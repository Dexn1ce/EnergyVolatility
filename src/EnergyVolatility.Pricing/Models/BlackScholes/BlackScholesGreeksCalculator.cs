using MathNet.Numerics.Distributions;
using EnergyVolatility.Pricing.Interfaces;

namespace EnergyVolatility.Pricing.Models.BlackScholes;

public sealed class BlackScholesGreeksCalculator
    : IOptionGreeksCalculator
{
    public OptionGreeks Calculate(
        BlackScholesParameters parameters)
    {
        BlackScholesInputValidator.Validate(parameters);

        double s = parameters.SpotPrice;
        double k = parameters.StrikePrice;
        double r = parameters.RiskFreeRate;
        double q = parameters.DividendYield;
        double t = parameters.TimeToMaturity;
        double sigma = parameters.Volatility;

        bool isCall = parameters.OptionType
            .Trim()
            .Equals(
                "Call",
                StringComparison.OrdinalIgnoreCase);

        if (t == 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(parameters.TimeToMaturity),
                "Analytical Greeks require positive maturity.");
        }

        if (sigma == 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(parameters.Volatility),
                "Analytical Greeks require positive volatility.");
        }

        double sqrtT = Math.Sqrt(t);

        double standardDeviation = sigma * sqrtT;

        if (!double.IsFinite(standardDeviation) ||
            standardDeviation <= 0)
        {
            throw new ArithmeticException(
                "Invalid volatility standard deviation.");
        }

        double discountRiskFree = Math.Exp(-r * t);

        double discountDividend = Math.Exp(-q * t);

        double discountedSpot = s * discountDividend;

        double discountedStrike = k * discountRiskFree;

        if (!double.IsFinite(discountedSpot) ||
            !double.IsFinite(discountedStrike) ||
            discountedSpot <= 0 ||
            discountedStrike <= 0)
        {
            throw new ArithmeticException(
                "Discounted prices are outside numerical range.");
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

        double nd1 = Normal.CDF(0, 1, d1);

        double nd2 = Normal.CDF(0, 1, d2);

        double nMinusD1 = Normal.CDF(0, 1, -d1);

        double nMinusD2 = Normal.CDF(0, 1, -d2);

        double pdfD1 = Normal.PDF(0, 1, d1);

        double delta = isCall
            ? discountDividend * nd1
            : -discountDividend * nMinusD1;

        double gamma =
            discountDividend * pdfD1 /
            s / standardDeviation;

        double vega =
            discountedSpot * pdfD1 * sqrtT;

        double thetaCommon =
            -0.5 * discountedSpot *
            pdfD1 * sigma / sqrtT;

        double theta = isCall
            ? thetaCommon
                - r * discountedStrike * nd2
                + q * discountedSpot * nd1
            : thetaCommon
                + r * discountedStrike * nMinusD2
                - q * discountedSpot * nMinusD1;

        double rho = isCall
            ? discountedStrike * nd2 * t
            : -discountedStrike * nMinusD2 * t;

        double dividendRho = isCall
            ? -discountedSpot * nd1 * t
            : discountedSpot * nMinusD1 * t;

        var result = new OptionGreeks
        {
            Delta = delta,
            Gamma = gamma,
            Vega = vega,
            Theta = theta,
            Rho = rho,
            DividendRho = dividendRho
        };

        ValidateResult(result);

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

    private static void ValidateResult(
        OptionGreeks result)
    {
        if (!double.IsFinite(result.Delta) ||
            !double.IsFinite(result.Gamma) ||
            !double.IsFinite(result.Vega) ||
            !double.IsFinite(result.Theta) ||
            !double.IsFinite(result.Rho) ||
            !double.IsFinite(result.DividendRho))
        {
            throw new ArithmeticException(
                "Non-finite analytical Greek calculated.");
        }
    }
}
