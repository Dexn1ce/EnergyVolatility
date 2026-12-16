using EnergyVolatility.Pricing.Models;
using EnergyVolatility.Pricing.Models.BlackScholes;
using Xunit;

namespace EnergyVolatility.UnitTests.BlackScholes;

public class BlackScholesInputValidatorTests
{
    private static BlackScholesParameters ValidParameters()
    {
        return new BlackScholesParameters
        {
            OptionType = "Call",
            SpotPrice = 100,
            StrikePrice = 100,
            RiskFreeRate = 0.05,
            DividendYield = 0.02,
            TimeToMaturity = 1,
            Volatility = 0.20
        };
    }

    [Theory]
    [InlineData("Call")]
    [InlineData("Put")]
    [InlineData("call")]
    [InlineData("PUT")]
    public void ValidOptionTypes_AreAccepted(string type)
    {
        BlackScholesInputValidator.Validate(
            ValidParameters() with { OptionType = type });
    }

    [Fact]
    public void InvalidOptionType_IsRejected()
    {
        Assert.Throws<ArgumentException>(() =>
            BlackScholesInputValidator.Validate(
                ValidParameters() with
                {
                    OptionType = "Invalid"
                }));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-100)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    public void InvalidSpotPrice_IsRejected(double spot)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            BlackScholesInputValidator.Validate(
                ValidParameters() with
                {
                    SpotPrice = spot
                }));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-100)]
    [InlineData(double.NaN)]
    public void InvalidStrikePrice_IsRejected(double strike)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            BlackScholesInputValidator.Validate(
                ValidParameters() with
                {
                    StrikePrice = strike
                }));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    public void InvalidMaturity_IsRejected(double maturity)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            BlackScholesInputValidator.Validate(
                ValidParameters() with
                {
                    TimeToMaturity = maturity
                }));
    }

    [Theory]
    [InlineData(-0.20)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    public void InvalidVolatility_IsRejected(double volatility)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            BlackScholesInputValidator.Validate(
                ValidParameters() with
                {
                    Volatility = volatility
                }));
    }

    [Fact]
    public void ZeroVolatility_IsAccepted()
    {
        BlackScholesInputValidator.Validate(
            ValidParameters() with { Volatility = 0 });
    }

    [Fact]
    public void ZeroMaturity_IsAccepted()
    {
        BlackScholesInputValidator.Validate(
            ValidParameters() with { TimeToMaturity = 0 });
    }

    [Fact]
    public void NegativeRiskFreeRate_IsAccepted()
    {
        BlackScholesInputValidator.Validate(
            ValidParameters() with { RiskFreeRate = -0.02 });
    }

    [Fact]
    public void NonFiniteRiskFreeRate_IsRejected()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            BlackScholesInputValidator.Validate(
                ValidParameters() with
                {
                    RiskFreeRate = double.NaN
                }));
    }

    [Fact]
    public void NonFiniteDividendYield_IsRejected()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            BlackScholesInputValidator.Validate(
                ValidParameters() with
                {
                    DividendYield = double.PositiveInfinity
                }));
    }

    [Fact]
    public void FromPricingInput_MapsParametersCorrectly()
    {
        var input = new OptionPricingInput
        {
            OptionType = "Put",
            SpotPrice = 163.31,
            StrikePrice = 160,
            RiskFreeRate = 0.043,
            DividendYield = 0.02,
            TimeToMaturity = 0.5
        };

        var parameters =
            BlackScholesParameters.FromPricingInput(
                input, 0.30);

        Assert.Equal("Put", parameters.OptionType);
        Assert.Equal(163.31, parameters.SpotPrice);
        Assert.Equal(160, parameters.StrikePrice);
        Assert.Equal(0.043, parameters.RiskFreeRate);
        Assert.Equal(0.02, parameters.DividendYield);
        Assert.Equal(0.5, parameters.TimeToMaturity);
        Assert.Equal(0.30, parameters.Volatility);
    }
}
