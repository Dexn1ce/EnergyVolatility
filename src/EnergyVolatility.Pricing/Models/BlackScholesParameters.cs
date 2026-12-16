namespace EnergyVolatility.Pricing.Models;

public sealed record BlackScholesParameters
{
    public string OptionType { get; init; } = "";

    public double SpotPrice { get; init; }

    public double StrikePrice { get; init; }

    public double RiskFreeRate { get; init; }

    public double DividendYield { get; init; }

    public double TimeToMaturity { get; init; }

    public double Volatility { get; init; }

    public static BlackScholesParameters FromPricingInput(
        OptionPricingInput input,
        double volatility)
    {
        ArgumentNullException.ThrowIfNull(input);

        return new BlackScholesParameters
        {
            OptionType = input.OptionType,
            SpotPrice = input.SpotPrice,
            StrikePrice = input.StrikePrice,
            RiskFreeRate = input.RiskFreeRate,
            DividendYield = input.DividendYield,
            TimeToMaturity = input.TimeToMaturity,
            Volatility = volatility
        };
    }
}
