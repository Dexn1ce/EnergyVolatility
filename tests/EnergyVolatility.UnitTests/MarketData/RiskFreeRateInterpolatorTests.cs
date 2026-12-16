using Xunit;
using EnergyVolatility.Domain.Entities;
using EnergyVolatility.Pricing.MarketData;

namespace EnergyVolatility.UnitTests.MarketData;

public class RiskFreeRateInterpolatorTests
{
    private readonly RiskFreeRateInterpolator _interpolator
        = new();

    private static RatePoint[] CreateCurve()
    {
        return new[]
        {
            new RatePoint
            {
                Tenor = "3 Mo",
                TenorInYears = 0.25,
                InterestRate = 0.040
            },
            new RatePoint
            {
                Tenor = "6 Mo",
                TenorInYears = 0.50,
                InterestRate = 0.042
            },
            new RatePoint
            {
                Tenor = "1 Yr",
                TenorInYears = 1.00,
                InterestRate = 0.045
            }
        };
    }

    [Fact]
    public void ExactTenor_ReturnsObservedRate()
    {
        double rate = _interpolator.Interpolate(
            CreateCurve(), 0.50);

        Assert.Equal(0.042, rate, 10);
    }

    [Fact]
    public void IntermediateTenor_ReturnsInterpolatedRate()
    {
        double rate = _interpolator.Interpolate(
            CreateCurve(), 0.375);

        Assert.Equal(0.041, rate, 10);
    }

    [Fact]
    public void BelowMinimumTenor_ReturnsFirstRate()
    {
        double rate = _interpolator.Interpolate(
            CreateCurve(), 1.0 / 365.0);

        Assert.Equal(0.040, rate, 10);
    }

    [Fact]
    public void AboveMaximumTenor_ReturnsLastRate()
    {
        double rate = _interpolator.Interpolate(
            CreateCurve(), 2.0);

        Assert.Equal(0.045, rate, 10);
    }

    [Fact]
    public void UnorderedTenors_AreSorted()
    {
        var points = CreateCurve().Reverse();

        double rate = _interpolator.Interpolate(
            points, 0.375);

        Assert.Equal(0.041, rate, 10);
    }

    [Fact]
    public void EmptyCurve_ThrowsException()
    {
        Assert.Throws<InvalidOperationException>(() =>
            _interpolator.Interpolate(
                Array.Empty<RatePoint>(), 0.5));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(double.NaN)]
    public void InvalidMaturity_ThrowsException(
        double maturity)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            _interpolator.Interpolate(
                CreateCurve(), maturity));
    }

    [Fact]
    public void DuplicateTenors_ThrowException()
    {
        var points = new[]
        {
            new RatePoint
            {
                TenorInYears = 0.5,
                InterestRate = 0.04
            },
            new RatePoint
            {
                TenorInYears = 0.5,
                InterestRate = 0.05
            }
        };

        Assert.Throws<ArgumentException>(() =>
            _interpolator.Interpolate(points, 0.5));
    }
}
