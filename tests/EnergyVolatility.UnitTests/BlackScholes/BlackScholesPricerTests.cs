using EnergyVolatility.Pricing.Models;
using EnergyVolatility.Pricing.Models.BlackScholes;
using Xunit;

namespace EnergyVolatility.UnitTests.BlackScholes;

public class BlackScholesPricerTests
{
    private readonly BlackScholesPricer _pricer = new();

    private static BlackScholesParameters Parameters()
    {
        return new BlackScholesParameters
        {
            OptionType = "Call",
            SpotPrice = 100,
            StrikePrice = 100,
            RiskFreeRate = 0.05,
            DividendYield = 0,
            TimeToMaturity = 1,
            Volatility = 0.20
        };
    }

    [Theory]
    [InlineData("Call", 10.4505835721856)]
    [InlineData("Put", 5.5735260222570)]
    public void StandardReferencePrices_AreCorrect(
        string type,
        double expected)
    {
        double price = _pricer.Price(
            Parameters() with { OptionType = type });

        Assert.Equal(expected, price, 8);
    }

    [Theory]
    [InlineData("Call", 9.2270055081540)]
    [InlineData("Put", 6.3300806275499)]
    public void DividendPayingReferencePrices_AreCorrect(
        string type,
        double expected)
    {
        double price = _pricer.Price(
            Parameters() with
            {
                OptionType = type,
                DividendYield = 0.02
            });

        Assert.Equal(expected, price, 8);
    }

    [Theory]
    [InlineData("Call", 110, 100, 10)]
    [InlineData("Call", 90, 100, 0)]
    [InlineData("Put", 90, 100, 10)]
    [InlineData("Put", 110, 100, 0)]
    public void AtExpiration_PriceEqualsPayoff(
        string type,
        double spot,
        double strike,
        double expected)
    {
        double price = _pricer.Price(
            Parameters() with
            {
                OptionType = type,
                SpotPrice = spot,
                StrikePrice = strike,
                TimeToMaturity = 0
            });

        Assert.Equal(expected, price);
    }

    [Theory]
    [InlineData("Call", 110)]
    [InlineData("Call", 90)]
    [InlineData("Put", 110)]
    [InlineData("Put", 90)]
    public void ZeroVolatility_EqualsLowerBound(
        string type,
        double spot)
    {
        var parameters = Parameters() with
        {
            OptionType = type,
            SpotPrice = spot,
            DividendYield = 0.02,
            Volatility = 0
        };

        double price = _pricer.Price(parameters);

        double a = spot * Math.Exp(-0.02);
        double b = 100 * Math.Exp(-0.05);

        double expected = type == "Call"
            ? Math.Max(a - b, 0)
            : Math.Max(b - a, 0);

        Assert.Equal(expected, price, 10);
    }

    [Theory]
    [InlineData(80, 100, 0.05, 0.02, 1, 0.20)]
    [InlineData(100, 100, 0.05, 0.02, 1, 0.20)]
    [InlineData(120, 100, 0.05, 0.02, 1, 0.20)]
    [InlineData(100, 110, -0.02, 0.03, 2, 0.40)]
    [InlineData(163.31, 90, 0.043, 0, 0.0044, 0.30)]
    public void PutCallParity_IsSatisfied(
        double spot,
        double strike,
        double rate,
        double dividend,
        double maturity,
        double volatility)
    {
        var parameters = new BlackScholesParameters
        {
            SpotPrice = spot,
            StrikePrice = strike,
            RiskFreeRate = rate,
            DividendYield = dividend,
            TimeToMaturity = maturity,
            Volatility = volatility
        };

        double call = _pricer.Price(
            parameters with { OptionType = "Call" });

        double put = _pricer.Price(
            parameters with { OptionType = "Put" });

        double expected =
            spot * Math.Exp(-dividend * maturity) -
            strike * Math.Exp(-rate * maturity);

        Assert.Equal(expected, call - put, 9);
    }

    [Theory]
    [InlineData("Call")]
    [InlineData("Put")]
    public void PriceIncreasesWithVolatility(string type)
    {
        var parameters = Parameters() with
        {
            OptionType = type
        };

        double low = _pricer.Price(
            parameters with { Volatility = 0.10 });

        double medium = _pricer.Price(
            parameters with { Volatility = 0.20 });

        double high = _pricer.Price(
            parameters with { Volatility = 0.40 });

        Assert.True(low < medium);
        Assert.True(medium < high);
    }

    [Fact]
    public void CallPriceIncreasesWithSpot()
    {
        double low = _pricer.Price(
            Parameters() with { SpotPrice = 90 });

        double high = _pricer.Price(
            Parameters() with { SpotPrice = 110 });

        Assert.True(high > low);
    }

    [Fact]
    public void PutPriceDecreasesWithSpot()
    {
        var parameters = Parameters() with
        {
            OptionType = "Put"
        };

        double low = _pricer.Price(
            parameters with { SpotPrice = 90 });

        double high = _pricer.Price(
            parameters with { SpotPrice = 110 });

        Assert.True(high < low);
    }

    [Fact]
    public void CallPriceDecreasesWithStrike()
    {
        double lowStrike = _pricer.Price(
            Parameters() with { StrikePrice = 90 });

        double highStrike = _pricer.Price(
            Parameters() with { StrikePrice = 110 });

        Assert.True(lowStrike > highStrike);
    }

    [Fact]
    public void PutPriceIncreasesWithStrike()
    {
        var parameters = Parameters() with
        {
            OptionType = "Put"
        };

        double lowStrike = _pricer.Price(
            parameters with { StrikePrice = 90 });

        double highStrike = _pricer.Price(
            parameters with { StrikePrice = 110 });

        Assert.True(highStrike > lowStrike);
    }

    [Theory]
    [InlineData("Call", 1, 100, 0.20, 1)]
    [InlineData("Put", 1000, 1, 0.20, 1)]
    [InlineData("Call", 1000, 1, 0.20, 1)]
    [InlineData("Put", 1, 1000, 0.20, 1)]
    [InlineData("Call", 100, 100, 0.20, 1e-10)]
    [InlineData("Put", 100, 100, 1e-10, 1)]
    [InlineData("Call", 100, 100, 10, 1)]
    [InlineData("Put", 100, 100, 10, 1)]
    public void ExtremeInputs_ProduceFiniteBoundedPrices(
        string type,
        double spot,
        double strike,
        double volatility,
        double maturity)
    {
        var parameters = Parameters() with
        {
            OptionType = type,
            SpotPrice = spot,
            StrikePrice = strike,
            Volatility = volatility,
            TimeToMaturity = maturity
        };

        double price = _pricer.Price(parameters);

        var bounds = EuropeanOptionPriceBounds.Calculate(
            type,
            spot,
            strike,
            parameters.RiskFreeRate,
            parameters.DividendYield,
            maturity);

        Assert.True(double.IsFinite(price));

        Assert.InRange(
            price,
            bounds.LowerBound,
            bounds.UpperBound);
    }

    [Theory]
    [InlineData("Call")]
    [InlineData("Put")]
    public void NegativeRiskFreeRate_ProducesValidPrice(
        string type)
    {
        double price = _pricer.Price(
            Parameters() with
            {
                OptionType = type,
                RiskFreeRate = -0.02
            });

        Assert.True(double.IsFinite(price));
        Assert.True(price > 0);
    }

    [Fact]
    public void MarketPricingInput_ProducesReferencePrice()
    {
        var input = new OptionPricingInput
        {
            OptionType = "Call",
            SpotPrice = 100,
            StrikePrice = 100,
            RiskFreeRate = 0.05,
            DividendYield = 0,
            TimeToMaturity = 1
        };

        double price = _pricer.Price(input, 0.20);

        Assert.Equal(10.4505835721856, price, 8);
    }

    [Fact]
    public void XomDeepInTheMoneyCall_CannotMatchMidpoint()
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

        double zeroVolatilityPrice =
            _pricer.Price(input, 0);

        double positiveVolatilityPrice =
            _pricer.Price(input, 0.30);

        Assert.True(
            zeroVolatilityPrice > input.MarketOptionPrice);

        Assert.True(
            positiveVolatilityPrice >= zeroVolatilityPrice);
    }

    [Fact]
    public void InvalidVolatility_ThrowsException()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            _pricer.Price(
                Parameters() with { Volatility = -0.20 }));
    }
}
