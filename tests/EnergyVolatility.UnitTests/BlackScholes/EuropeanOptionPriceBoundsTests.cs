using EnergyVolatility.Pricing.Models;
using EnergyVolatility.Pricing.Models.BlackScholes;
using Xunit;

namespace EnergyVolatility.UnitTests.BlackScholes;

public class EuropeanOptionPriceBoundsTests
{
    [Fact]
    public void CallBounds_WithZeroRates_AreCorrect()
    {
        var bounds = EuropeanOptionPriceBounds.Calculate(
            "Call", 100, 90, 0, 0, 1);

        Assert.Equal(10.0, bounds.LowerBound, 10);
        Assert.Equal(100.0, bounds.UpperBound, 10);
    }

    [Fact]
    public void PutBounds_WithZeroRates_AreCorrect()
    {
        var bounds = EuropeanOptionPriceBounds.Calculate(
            "Put", 90, 100, 0, 0, 1);

        Assert.Equal(10.0, bounds.LowerBound, 10);
        Assert.Equal(100.0, bounds.UpperBound, 10);
    }

    [Fact]
    public void OutOfTheMoneyCall_HasZeroLowerBound()
    {
        var bounds = EuropeanOptionPriceBounds.Calculate(
            "Call", 90, 100, 0, 0, 1);

        Assert.Equal(0.0, bounds.LowerBound);
    }

    [Fact]
    public void OutOfTheMoneyPut_HasZeroLowerBound()
    {
        var bounds = EuropeanOptionPriceBounds.Calculate(
            "Put", 100, 90, 0, 0, 1);

        Assert.Equal(0.0, bounds.LowerBound);
    }

    [Fact]
    public void CallBounds_WithDividendYield_AreCorrect()
    {
        var bounds = EuropeanOptionPriceBounds.Calculate(
            "Call", 100, 90, 0.05, 0.02, 1);

        double discountedSpot = 100 * Math.Exp(-0.02);
        double discountedStrike = 90 * Math.Exp(-0.05);

        Assert.Equal(
            discountedSpot - discountedStrike,
            bounds.LowerBound, 10);

        Assert.Equal(
            discountedSpot,
            bounds.UpperBound, 10);
    }

    [Fact]
    public void PutBounds_WithDividendYield_AreCorrect()
    {
        var bounds = EuropeanOptionPriceBounds.Calculate(
            "Put", 90, 100, 0.05, 0.02, 1);

        double discountedSpot = 90 * Math.Exp(-0.02);
        double discountedStrike = 100 * Math.Exp(-0.05);

        Assert.Equal(
            discountedStrike - discountedSpot,
            bounds.LowerBound, 10);

        Assert.Equal(
            discountedStrike,
            bounds.UpperBound, 10);
    }

    [Fact]
    public void NegativeRiskFreeRate_IsSupported()
    {
        var bounds = EuropeanOptionPriceBounds.Calculate(
            "Put", 100, 100, -0.02, 0, 1);

        Assert.Equal(
            100 * Math.Exp(0.02) - 100,
            bounds.LowerBound, 10);
    }

    [Theory]
    [InlineData("Call", 110, 100, 10)]
    [InlineData("Put", 90, 100, 10)]
    [InlineData("Call", 90, 100, 0)]
    [InlineData("Put", 110, 100, 0)]
    public void AtExpiration_BoundsEqualPayoff(
        string optionType,
        double spot,
        double strike,
        double payoff)
    {
        var bounds = EuropeanOptionPriceBounds.Calculate(
            optionType, spot, strike, 0.05, 0.02, 0);

        Assert.Equal(payoff, bounds.LowerBound);
        Assert.Equal(payoff, bounds.UpperBound);
    }

    [Fact]
    public void PriceInsideBounds_IsValid()
    {
        var result = EuropeanOptionPriceBounds.Validate(
            "Call", 100, 90, 0, 0, 1, 15);

        Assert.True(result.IsValid);
        Assert.Null(result.FailureReason);
    }

    [Fact]
    public void PriceBelowLowerBound_IsRejected()
    {
        var result = EuropeanOptionPriceBounds.Validate(
            "Call", 100, 90, 0, 0, 1, 5);

        Assert.False(result.IsValid);
        Assert.Equal(
            "BelowLowerPriceBound",
            result.FailureReason);
    }

    [Fact]
    public void PriceAboveUpperBound_IsRejected()
    {
        var result = EuropeanOptionPriceBounds.Validate(
            "Call", 100, 90, 0, 0, 1, 101);

        Assert.False(result.IsValid);
        Assert.Equal(
            "AboveUpperPriceBound",
            result.FailureReason);
    }

    [Fact]
    public void NegativeMarketPrice_IsRejected()
    {
        var result = EuropeanOptionPriceBounds.Validate(
            "Call", 100, 90, 0, 0, 1, -1);

        Assert.False(result.IsValid);
        Assert.Equal(
            "InvalidMarketPrice",
            result.FailureReason);
    }

    [Fact]
    public void NaNMarketPrice_IsRejected()
    {
        var result = EuropeanOptionPriceBounds.Validate(
            "Call", 100, 90, 0, 0, 1, double.NaN);

        Assert.False(result.IsValid);
        Assert.Equal(
            "InvalidMarketPrice",
            result.FailureReason);
    }

    [Fact]
    public void PriceAtLowerBound_IsValid()
    {
        var result = EuropeanOptionPriceBounds.Validate(
            "Call", 100, 90, 0, 0, 1, 10);

        Assert.True(result.IsValid);
    }

    [Fact]
    public void PriceAtUpperBound_SatisfiesClosedBounds()
    {
        var result = EuropeanOptionPriceBounds.Validate(
            "Call", 100, 90, 0, 0, 1, 100);

        Assert.True(result.IsValid);
    }

    [Fact]
    public void FloatingPointTolerance_IsRespected()
    {
        var result = EuropeanOptionPriceBounds.Validate(
            "Call", 100, 90, 0, 0, 1,
            10 - 1e-10);

        Assert.True(result.IsValid);
    }

    [Fact]
    public void InvalidOptionType_ThrowsException()
    {
        Assert.Throws<ArgumentException>(() =>
            EuropeanOptionPriceBounds.Calculate(
                "Invalid", 100, 90, 0, 0, 1));
    }

    [Fact]
    public void NegativeMaturity_ThrowsException()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            EuropeanOptionPriceBounds.Calculate(
                "Call", 100, 90, 0, 0, -1));
    }

    [Fact]
    public void InvalidSpotPrice_ThrowsException()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            EuropeanOptionPriceBounds.Calculate(
                "Call", 0, 90, 0, 0, 1));
    }

    [Fact]
    public void InvalidStrikePrice_ThrowsException()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            EuropeanOptionPriceBounds.Calculate(
                "Call", 100, -90, 0, 0, 1));
    }

    [Fact]
    public void NonFiniteRiskFreeRate_ThrowsException()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            EuropeanOptionPriceBounds.Calculate(
                "Call", 100, 90, double.NaN, 0, 1));
    }

    [Fact]
    public void NonFiniteDividendYield_ThrowsException()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            EuropeanOptionPriceBounds.Calculate(
                "Call", 100, 90, 0,
                double.PositiveInfinity, 1));
    }

    [Fact]
    public void XomMarketObservation_ViolatesLowerBound()
    {
        var input = new OptionPricingInput
        {
            OptionType = "Call",
            SpotPrice = 163.31,
            StrikePrice = 90,
            RiskFreeRate = 0.043,
            DividendYield = 0,
            TimeToMaturity = 0.004403658524701927,
            MarketOptionPrice = 72.05
        };

        var result =
            EuropeanOptionPriceBounds.Validate(input);

        Assert.False(result.IsValid);

        Assert.Equal(
            "BelowLowerPriceBound",
            result.FailureReason);

        Assert.InRange(
            result.LowerBound, 73.32, 73.34);
    }
}
