using EnergyVolatility.Domain.Entities;
using EnergyVolatility.Pricing.Interfaces;

namespace EnergyVolatility.Pricing.MarketData;

public sealed class RiskFreeRateInterpolator
    : IInterestRateInterpolator
{
    public double Interpolate(
        IEnumerable<RatePoint> ratePoints,
        double timeToMaturity)
    {
        ArgumentNullException.ThrowIfNull(ratePoints);

        if (!double.IsFinite(timeToMaturity) ||
            timeToMaturity <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(timeToMaturity));
        }

        var points = ratePoints
            .OrderBy(x => x.TenorInYears)
            .ToArray();

        if (points.Length == 0)
        {
            throw new InvalidOperationException(
                "The yield curve contains no rate points.");
        }

        ValidateRatePoints(points);

        // Flat extrapolation below the minimum tenor.
        if (timeToMaturity <= points[0].TenorInYears)
        {
            return points[0].InterestRate;
        }

        // Flat extrapolation above the maximum tenor.
        if (timeToMaturity >= points[^1].TenorInYears)
        {
            return points[^1].InterestRate;
        }

        int left = 0;
        int right = points.Length - 1;

        // Locate the surrounding tenors.
        while (right - left > 1)
        {
            int middle = left + (right - left) / 2;

            if (points[middle].TenorInYears <= timeToMaturity)
            {
                left = middle;
            }
            else
            {
                right = middle;
            }
        }

        double t1 = points[left].TenorInYears;
        double t2 = points[right].TenorInYears;

        double r1 = points[left].InterestRate;
        double r2 = points[right].InterestRate;

        double weight =
            (timeToMaturity - t1) / (t2 - t1);

        return r1 + weight * (r2 - r1);
    }

    private static void ValidateRatePoints(
        IReadOnlyList<RatePoint> points)
    {
        for (int i = 0; i < points.Count; i++)
        {
            var point = points[i];

            if (!double.IsFinite(point.TenorInYears) ||
                point.TenorInYears <= 0)
            {
                throw new ArgumentException(
                    "Invalid Treasury tenor.");
            }

            if (!double.IsFinite(point.InterestRate))
            {
                throw new ArgumentException(
                    "Invalid Treasury interest rate.");
            }

            if (i > 0 &&
                point.TenorInYears <=
                    points[i - 1].TenorInYears)
            {
                throw new ArgumentException(
                    "Duplicate Treasury maturity.");
            }
        }
    }
}
