namespace EnergyVolatility.Pricing.Models;

public sealed record ValidatedOptionQuote
{
    public required OptionPricingInput PricingInput
    {
        get;
        init;
    }

    public required MarketPriceValidationResult Validation
    {
        get;
        init;
    }

    public bool IsValidForImpliedVolatility =>
        Validation.IsValidForImpliedVolatility;

    public bool IsOutOfTheMoney =>
        PricingInput.IsOutOfTheMoney;

    public bool IsValidOutOfTheMoney =>
        IsValidForImpliedVolatility &&
        IsOutOfTheMoney;
}
