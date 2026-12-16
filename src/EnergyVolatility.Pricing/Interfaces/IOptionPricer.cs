using EnergyVolatility.Pricing.Models;

namespace EnergyVolatility.Pricing.Interfaces;

public interface IOptionPricer
{
    double Price(BlackScholesParameters parameters);
}
