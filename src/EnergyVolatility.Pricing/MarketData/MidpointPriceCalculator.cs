namespace EnergyVolatility.Pricing.MarketData;

public static class MidpointPriceCalculator
{
    public static double Calculate(double bid, double ask)
    {
        Validate(bid, ask);

        return bid + (ask - bid) / 2.0;
    }

    public static double AbsoluteSpread(
        double bid,
        double ask)
    {
        Validate(bid, ask);

        return ask - bid;
    }

    public static double RelativeSpread(
        double bid,
        double ask)
    {
        double midpoint = Calculate(bid, ask);

        if (midpoint <= 0)
            throw new InvalidOperationException(
                "Relative spread requires a positive midpoint.");

        return (ask - bid) / midpoint;
    }

    private static void Validate(double bid, double ask)
    {
        if (!double.IsFinite(bid) || bid < 0)
            throw new ArgumentOutOfRangeException(
                nameof(bid));

        if (!double.IsFinite(ask) || ask < bid)
            throw new ArgumentOutOfRangeException(
                nameof(ask));
    }
}
