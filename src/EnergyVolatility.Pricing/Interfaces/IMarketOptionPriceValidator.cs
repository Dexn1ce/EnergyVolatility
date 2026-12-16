using EnergyVolatility.Pricing.Models;

namespace EnergyVolatility.Pricing.Interfaces;

public interface IMarketOptionPriceValidator
{
    MarketPriceValidationResult Validate(
        OptionPricingInput input);
}
