namespace EnergyVolatility.Pricing.MarketData;

public static class MoneynessCalculator
{
    public static double SpotMoneyness(
        double strikePrice,
        double spotPrice)
    {
        Validate(strikePrice, spotPrice);

        return strikePrice / spotPrice;
    }

    public static double ForwardMoneyness(
        double strikePrice,
        double forwardPrice)
    {
        Validate(strikePrice, forwardPrice);

        return strikePrice / forwardPrice;
    }

    public static double LogForwardMoneyness(
        double strikePrice,
        double forwardPrice)
    {
        Validate(strikePrice, forwardPrice);

        return Math.Log(strikePrice)
             - Math.Log(forwardPrice);
    }

    public static bool IsOutOfTheMoney(
        string optionType,
        double strikePrice,
        double forwardPrice)
    {
        Validate(strikePrice, forwardPrice);

        ArgumentNullException.ThrowIfNull(optionType);

        return optionType.ToUpperInvariant() switch
        {
            "CALL" => strikePrice > forwardPrice,

            "PUT" => strikePrice < forwardPrice,

            _ => throw new ArgumentException(
                "Option type must be Call or Put.",
                nameof(optionType))
        };
    }

    private static void Validate(
        double strikePrice,
        double referencePrice)
    {
        if (!double.IsFinite(strikePrice) ||
            strikePrice <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(strikePrice));
        }

        if (!double.IsFinite(referencePrice) ||
            referencePrice <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(referencePrice));
        }
    }
}
