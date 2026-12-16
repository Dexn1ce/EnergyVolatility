using Xunit;
using EnergyVolatility.Pricing.MarketData;

namespace EnergyVolatility.UnitTests.MarketData;

public class MoneynessCalculatorTests
{
    [Theory]
    [InlineData(100, 100, 1.0)]
    [InlineData(120, 100, 1.2)]
    [InlineData(80, 100, 0.8)]
    public void SpotMoneyness_ReturnsExpectedRatio(
        double strike,
        double spot,
        double expected)
    {
        double result =
            MoneynessCalculator.SpotMoneyness(
                strike, spot);

        Assert.Equal(expected, result, 10);
    }

    [Fact]
    public void ForwardMoneyness_ReturnsExpectedRatio()
    {
        double result =
            MoneynessCalculator.ForwardMoneyness(
                110, 105);

        Assert.Equal(110.0 / 105.0, result, 10);
    }

    [Fact]
    public void LogForwardMoneyness_AtTheMoney_ReturnsZero()
    {
        double result =
            MoneynessCalculator.LogForwardMoneyness(
                100, 100);

        Assert.Equal(0, result, 10);
    }

    [Fact]
    public void LogForwardMoneyness_ReturnsExpectedValue()
    {
        double result =
            MoneynessCalculator.LogForwardMoneyness(
                120, 100);

        Assert.Equal(Math.Log(1.2), result, 10);
    }

    [Theory]
    [InlineData("Call", 120, 100, true)]
    [InlineData("Call", 80, 100, false)]
    [InlineData("Put", 80, 100, true)]
    [InlineData("Put", 120, 100, false)]
    [InlineData("Call", 100, 100, false)]
    [InlineData("Put", 100, 100, false)]
    [InlineData("CALL", 120, 100, true)]
    public void IsOutOfTheMoney_ReturnsExpectedResult(
        string optionType,
        double strike,
        double forward,
        bool expected)
    {
        bool result =
            MoneynessCalculator.IsOutOfTheMoney(
                optionType, strike, forward);

        Assert.Equal(expected, result);
    }

    [Theory]
    [InlineData(0, 100)]
    [InlineData(-100, 100)]
    [InlineData(100, 0)]
    [InlineData(100, -100)]
    [InlineData(double.NaN, 100)]
    [InlineData(100, double.PositiveInfinity)]
    public void InvalidPrices_ThrowException(
        double strike,
        double reference)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            MoneynessCalculator.SpotMoneyness(
                strike, reference));

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            MoneynessCalculator.ForwardMoneyness(
                strike, reference));

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            MoneynessCalculator.LogForwardMoneyness(
                strike, reference));
    }

    [Fact]
    public void InvalidOptionType_ThrowsException()
    {
        Assert.Throws<ArgumentException>(() =>
            MoneynessCalculator.IsOutOfTheMoney(
                "Invalid", 100, 100));
    }

    [Fact]
    public void ExtremePrices_LogMoneynessRemainsFinite()
    {
        double result =
            MoneynessCalculator.LogForwardMoneyness(
                1e308, 1e-308);

        Assert.True(double.IsFinite(result));

        Assert.Equal(
            616 * Math.Log(10),
            result,
            10);
    }
}
