using EnergyVolatility.Pricing.Models;

namespace EnergyVolatility.Pricing.Interfaces;

/// <summary>
/// Defines a numerical solver for calculating implied
/// volatility from an observed market option price.
/// </summary>
public interface IImpliedVolatilitySolver
{
    /// <summary>
    /// Calculates the implied volatility corresponding
    /// to the supplied option pricing input.
    /// </summary>
    /// <param name="input">
    /// Preprocessed market data and option pricing parameters.
    /// </param>
    /// <returns>
    /// The calculation result, including convergence status
    /// and numerical diagnostics.
    /// </returns>
    ImpliedVolatilityResult Solve(OptionPricingInput input);
}
