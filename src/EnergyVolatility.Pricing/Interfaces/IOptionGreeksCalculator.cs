using EnergyVolatility.Pricing.Models;

namespace EnergyVolatility.Pricing.Interfaces;

public interface IOptionGreeksCalculator
{
    OptionGreeks Calculate(
        BlackScholesParameters parameters);
}
