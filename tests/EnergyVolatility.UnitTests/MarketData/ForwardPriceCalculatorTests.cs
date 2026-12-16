using Xunit;
using EnergyVolatility.Pricing.MarketData;

namespace EnergyVolatility.UnitTests.MarketData;

public class ForwardPriceCalculatorTests
{
    [Fact]
    public void ZeroMaturity_ReturnsSpotPrice()
    {
        double forward = ForwardPriceCalculator.Calculate(
            100, 0.05, 0.02, 0);

        Assert.Equal(100, forward, 10);
    }

    [Fact]
    public void PositiveCarry_ReturnsHigherForward()
    {
        double forward = ForwardPriceCalculator.Calculate(
            100, 0.05, 0.02, 1);

        double expected = 100 * Math.Exp(0.03);

        Assert.Equal(expected, forward, 10);
        Assert.True(forward > 100);
    }

    [Fact]
    public void EqualRates_ReturnsSpotPrice()
    {
        double forward = ForwardPriceCalculator.Calculate(
            100, 0.04, 0.04, 1);

        Assert.Equal(100, forward, 10);
    }

    [Fact]
    public void NegativeCarry_ReturnsLowerForward()
    {
        double forward = ForwardPriceCalculator.Calculate(
            100, 0.02, 0.05, 1);

        double expected = 100 * Math.Exp(-0.03);

        Assert.Equal(expected, forward, 10);
        Assert.True(forward < 100);
    }

    [Fact]
    public void InvalidSpotPrice_ThrowsException()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            ForwardPriceCalculator.Calculate(
                -100, 0.05, 0.02, 1));
    }

    [Fact]
    public void NegativeMaturity_ThrowsException()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            ForwardPriceCalculator.Calculate(
                100, 0.05, 0.02, -1));
    }

    [Fact]
    public void NonFiniteRate_ThrowsException()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            ForwardPriceCalculator.Calculate(
                100, double.NaN, 0.02, 1));
    }

    [Fact]
    public void Overflow_ThrowsException()
    {
        Assert.Throws<ArithmeticException>(() =>
            ForwardPriceCalculator.Calculate(
                100, 1000, 0, 1));
    }
}
