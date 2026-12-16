using EnergyVolatility.Pricing.MarketData;

namespace EnergyVolatility.UnitTests.MarketData;

public class MidpointPriceCalculatorTests
{
    [Theory]
    [InlineData(4.0, 5.0, 4.5)]
    [InlineData(70.4, 73.7, 72.05)]
    [InlineData(10.0, 10.0, 10.0)]
    public void Calculate_ReturnsExpectedMidpoint(
        double bid,
        double ask,
        double expected)
    {
        Assert.Equal(
            expected,
            MidpointPriceCalculator.Calculate(bid, ask),
            10);
    }

    [Fact]
    public void RelativeSpread_ReturnsExpectedValue()
    {
        Assert.Equal(
            1.0 / 4.5,
            MidpointPriceCalculator.RelativeSpread(4, 5),
            10);
    }

    [Fact]
    public void CrossedQuote_ThrowsException()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => MidpointPriceCalculator.Calculate(5, 4));
    }

    [Fact]
    public void NegativeBid_ThrowsException()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => MidpointPriceCalculator.Calculate(-1, 4));
    }

    [Fact]
    public void ZeroMidpoint_RelativeSpreadThrows()
    {
        Assert.Throws<InvalidOperationException>(
            () => MidpointPriceCalculator.RelativeSpread(0, 0));
    }
}
