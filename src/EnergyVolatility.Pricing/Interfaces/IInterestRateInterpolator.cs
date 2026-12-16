using EnergyVolatility.Domain.Entities;

namespace EnergyVolatility.Pricing.Interfaces;

public interface IInterestRateInterpolator
{
    double Interpolate(
        IEnumerable<RatePoint> ratePoints,
        double timeToMaturity);
}
