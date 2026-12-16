namespace EnergyVolatility.Pricing.Models.BlackScholes;

public static class BlackScholesInputValidator
{
    public static void Validate(
        BlackScholesParameters parameters)
    {
        ArgumentNullException.ThrowIfNull(parameters);

        string? optionType =
            parameters.OptionType?.Trim().ToUpperInvariant();

        if (optionType != "CALL" && optionType != "PUT")
        {
            throw new ArgumentException(
                "Option type must be Call or Put.",
                nameof(parameters.OptionType));
        }

        ValidatePositive(
            parameters.SpotPrice,
            nameof(parameters.SpotPrice));

        ValidatePositive(
            parameters.StrikePrice,
            nameof(parameters.StrikePrice));

        ValidateFinite(
            parameters.RiskFreeRate,
            nameof(parameters.RiskFreeRate));

        ValidateFinite(
            parameters.DividendYield,
            nameof(parameters.DividendYield));

        ValidateNonNegative(
            parameters.TimeToMaturity,
            nameof(parameters.TimeToMaturity));

        ValidateNonNegative(
            parameters.Volatility,
            nameof(parameters.Volatility));
    }

    private static void ValidatePositive(
        double value,
        string parameterName)
    {
        if (!double.IsFinite(value) || value <= 0)
        {
            throw new ArgumentOutOfRangeException(
                parameterName,
                "Value must be finite and positive.");
        }
    }

    private static void ValidateFinite(
        double value,
        string parameterName)
    {
        if (!double.IsFinite(value))
        {
            throw new ArgumentOutOfRangeException(
                parameterName,
                "Value must be finite.");
        }
    }

    private static void ValidateNonNegative(
        double value,
        string parameterName)
    {
        if (!double.IsFinite(value) || value < 0)
        {
            throw new ArgumentOutOfRangeException(
                parameterName,
                "Value must be finite and nonnegative.");
        }
    }
}
