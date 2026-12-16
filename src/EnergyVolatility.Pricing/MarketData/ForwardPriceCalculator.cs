namespace EnergyVolatility.Pricing.MarketData;

public static class ForwardPriceCalculator
{
    public static double Calculate(
        double spotPrice,
        double riskFreeRate,
        double dividendYield,
        double timeToMaturity)
    {
        if (!double.IsFinite(spotPrice) ||
            spotPrice <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(spotPrice));
        }

        if (!double.IsFinite(riskFreeRate))
        {
            throw new ArgumentOutOfRangeException(
                nameof(riskFreeRate));
        }

        if (!double.IsFinite(dividendYield))
        {
            throw new ArgumentOutOfRangeException(
                nameof(dividendYield));
        }

        if (!double.IsFinite(timeToMaturity) ||
            timeToMaturity < 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(timeToMaturity));
        }

        double forwardPrice =
            spotPrice * Math.Exp(
                (riskFreeRate - dividendYield) *
                timeToMaturity);

        if (!double.IsFinite(forwardPrice) ||
            forwardPrice <= 0)
        {
            throw new ArithmeticException(
                "Invalid calculated forward price.");
        }

        return forwardPrice;
    }
}
