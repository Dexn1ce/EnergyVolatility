using EnergyVolatility.Pricing.Models;
using EnergyVolatility.Pricing.Models.BlackScholes;
using Xunit;

namespace EnergyVolatility.UnitTests.BlackScholes;

public class BlackScholesGreeksCalculatorTests
{
    private readonly BlackScholesGreeksCalculator
        _calculator = new();

    private readonly BlackScholesPricer
        _pricer = new();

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

    // Analytical reference values

    [Fact]
    public void CallReferenceGreeks_AreCorrect()
    {
        var g = _calculator.Calculate(Parameters());

        Assert.Equal(0.6368306512, g.Delta, 8);
        Assert.Equal(0.0187620173, g.Gamma, 8);
        Assert.Equal(37.5240346917, g.Vega, 8);
        Assert.Equal(-6.4140275464, g.Theta, 8);
        Assert.Equal(53.2324815454, g.Rho, 8);
        Assert.Equal(-63.6830651176, g.DividendRho, 8);
    }

    [Fact]
    public void PutReferenceGreeks_AreCorrect()
    {
        var g = _calculator.Calculate(
            Parameters() with { OptionType = "Put" });

        Assert.Equal(-0.3631693488, g.Delta, 8);
        Assert.Equal(0.0187620173, g.Gamma, 8);
        Assert.Equal(37.5240346917, g.Vega, 8);
        Assert.Equal(-1.6578804239, g.Theta, 8);
        Assert.Equal(-41.8904609047, g.Rho, 8);
        Assert.Equal(36.3169348824, g.DividendRho, 8);
    }

    // Finite difference validation

    [Theory]
    [InlineData("Call", 80)]
    [InlineData("Call", 100)]
    [InlineData("Call", 120)]
    [InlineData("Put", 80)]
    [InlineData("Put", 100)]
    [InlineData("Put", 120)]
    public void Delta_MatchesFiniteDifference(
        string type,
        double spot)
    {
        var p = Parameters() with
        {
            OptionType = type,
            SpotPrice = spot,
            DividendYield = 0.02
        };

        double h = 1e-3;

        double fd =
            (_pricer.Price(p with
                { SpotPrice = spot + h }) -
             _pricer.Price(p with
                { SpotPrice = spot - h }))
            / (2 * h);

        double analytical =
            _calculator.Calculate(p).Delta;

        Assert.InRange(
            Math.Abs(analytical - fd), 0, 1e-7);
    }

    [Theory]
    [InlineData("Call", 80)]
    [InlineData("Call", 100)]
    [InlineData("Call", 120)]
    [InlineData("Put", 80)]
    [InlineData("Put", 100)]
    [InlineData("Put", 120)]
    public void Gamma_MatchesFiniteDifference(
        string type,
        double spot)
    {
        var p = Parameters() with
        {
            OptionType = type,
            SpotPrice = spot,
            DividendYield = 0.02
        };

        double h = 0.01;

        double fd =
            (_pricer.Price(p with
                { SpotPrice = spot + h })
             - 2 * _pricer.Price(p)
             + _pricer.Price(p with
                { SpotPrice = spot - h }))
            / (h * h);

        double analytical =
            _calculator.Calculate(p).Gamma;

        Assert.InRange(
            Math.Abs(analytical - fd), 0, 1e-6);
    }

    [Theory]
    [InlineData("Call", 80)]
    [InlineData("Call", 100)]
    [InlineData("Call", 120)]
    [InlineData("Put", 80)]
    [InlineData("Put", 100)]
    [InlineData("Put", 120)]
    public void Vega_MatchesFiniteDifference(
        string type,
        double spot)
    {
        var p = Parameters() with
        {
            OptionType = type,
            SpotPrice = spot,
            DividendYield = 0.02
        };

        double h = 1e-5;

        double fd =
            (_pricer.Price(p with
                { Volatility = p.Volatility + h })
             - _pricer.Price(p with
                { Volatility = p.Volatility - h }))
            / (2 * h);

        double analytical =
            _calculator.Calculate(p).Vega;

        Assert.InRange(
            Math.Abs(analytical - fd), 0, 1e-5);
    }

    [Theory]
    [InlineData("Call")]
    [InlineData("Put")]
    public void Theta_MatchesFiniteDifference(
        string type)
    {
        var p = Parameters() with
        {
            OptionType = type,
            DividendYield = 0.02
        };

        double h = 1e-5;

        double fd =
            -(_pricer.Price(p with
                { TimeToMaturity = p.TimeToMaturity + h })
              - _pricer.Price(p with
                { TimeToMaturity = p.TimeToMaturity - h }))
            / (2 * h);

        double analytical =
            _calculator.Calculate(p).Theta;

        Assert.InRange(
            Math.Abs(analytical - fd), 0, 1e-5);
    }

    [Theory]
    [InlineData("Call")]
    [InlineData("Put")]
    public void Rho_MatchesFiniteDifference(
        string type)
    {
        var p = Parameters() with
        {
            OptionType = type,
            DividendYield = 0.02
        };

        double h = 1e-5;

        double fd =
            (_pricer.Price(p with
                { RiskFreeRate = p.RiskFreeRate + h })
             - _pricer.Price(p with
                { RiskFreeRate = p.RiskFreeRate - h }))
            / (2 * h);

        double analytical =
            _calculator.Calculate(p).Rho;

        Assert.InRange(
            Math.Abs(analytical - fd), 0, 1e-5);
    }

    [Theory]
    [InlineData("Call")]
    [InlineData("Put")]
    public void DividendRho_MatchesFiniteDifference(
        string type)
    {
        var p = Parameters() with
        {
            OptionType = type,
            DividendYield = 0.02
        };

        double h = 1e-5;

        double fd =
            (_pricer.Price(p with
                { DividendYield = p.DividendYield + h })
             - _pricer.Price(p with
                { DividendYield = p.DividendYield - h }))
            / (2 * h);

        double analytical =
            _calculator.Calculate(p).DividendRho;

        Assert.InRange(
            Math.Abs(analytical - fd), 0, 1e-5);
    }

    // Put-call parity derivative identities

    [Fact]
    public void CallAndPutGamma_AreEqual()
    {
        var p = Parameters();

        var call = _calculator.Calculate(p);

        var put = _calculator.Calculate(
            p with { OptionType = "Put" });

        Assert.Equal(call.Gamma, put.Gamma, 12);
    }

    [Fact]
    public void CallAndPutVega_AreEqual()
    {
        var p = Parameters();

        var call = _calculator.Calculate(p);

        var put = _calculator.Calculate(
            p with { OptionType = "Put" });

        Assert.Equal(call.Vega, put.Vega, 12);
    }

    [Fact]
    public void DeltaParity_IsSatisfied()
    {
        var p = Parameters() with
        {
            DividendYield = 0.02
        };

        var call = _calculator.Calculate(p);

        var put = _calculator.Calculate(
            p with { OptionType = "Put" });

        double expected = Math.Exp(
            -p.DividendYield * p.TimeToMaturity);

        Assert.Equal(
            expected, call.Delta - put.Delta, 10);
    }

    [Fact]
    public void RhoParity_IsSatisfied()
    {
        var p = Parameters();

        var call = _calculator.Calculate(p);

        var put = _calculator.Calculate(
            p with { OptionType = "Put" });

        double expected =
            p.StrikePrice *
            p.TimeToMaturity *
            Math.Exp(
                -p.RiskFreeRate * p.TimeToMaturity);

        Assert.Equal(
            expected, call.Rho - put.Rho, 10);
    }

    [Fact]
    public void DividendRhoParity_IsSatisfied()
    {
        var p = Parameters() with
        {
            DividendYield = 0.02
        };

        var call = _calculator.Calculate(p);

        var put = _calculator.Calculate(
            p with { OptionType = "Put" });

        double expected =
            -p.SpotPrice *
            p.TimeToMaturity *
            Math.Exp(
                -p.DividendYield * p.TimeToMaturity);

        Assert.Equal(
            expected,
            call.DividendRho - put.DividendRho,
            10);
    }

    [Fact]
    public void ThetaParity_IsSatisfied()
    {
        var p = Parameters() with
        {
            DividendYield = 0.02
        };

        var call = _calculator.Calculate(p);

        var put = _calculator.Calculate(
            p with { OptionType = "Put" });

        double expected =
            p.DividendYield *
            p.SpotPrice *
            Math.Exp(
                -p.DividendYield * p.TimeToMaturity)
            - p.RiskFreeRate *
            p.StrikePrice *
            Math.Exp(
                -p.RiskFreeRate * p.TimeToMaturity);

        Assert.Equal(
            expected, call.Theta - put.Theta, 10);
    }

    // Mathematical properties

    [Theory]
    [InlineData("Call", 80)]
    [InlineData("Call", 100)]
    [InlineData("Call", 120)]
    [InlineData("Put", 80)]
    [InlineData("Put", 100)]
    [InlineData("Put", 120)]
    public void GammaAndVega_ArePositive(
        string type,
        double spot)
    {
        var g = _calculator.Calculate(
            Parameters() with
            {
                OptionType = type,
                SpotPrice = spot
            });

        Assert.True(g.Gamma > 0);
        Assert.True(g.Vega > 0);
    }

    [Fact]
    public void CallDelta_IsBetweenZeroAndOne()
    {
        var g = _calculator.Calculate(Parameters());

        Assert.InRange(g.Delta, 0, 1);
    }

    [Fact]
    public void PutDelta_IsBetweenMinusOneAndZero()
    {
        var g = _calculator.Calculate(
            Parameters() with { OptionType = "Put" });

        Assert.InRange(g.Delta, -1, 0);
    }

    [Fact]
    public void CallRho_IsPositive()
    {
        Assert.True(
            _calculator.Calculate(Parameters()).Rho > 0);
    }

    [Fact]
    public void PutRho_IsNegative()
    {
        var g = _calculator.Calculate(
            Parameters() with { OptionType = "Put" });

        Assert.True(g.Rho < 0);
    }

    // Units and boundary conditions

    [Fact]
    public void ScaledGreeks_AreCorrect()
    {
        var g = _calculator.Calculate(Parameters());

        Assert.Equal(
            g.Vega / 100,
            g.VegaPerPercentagePoint);

        Assert.Equal(
            g.Theta / 365,
            g.ThetaPerDay);

        Assert.Equal(
            g.Rho / 100,
            g.RhoPerPercentagePoint);

        Assert.Equal(
            g.DividendRho / 100,
            g.DividendRhoPerPercentagePoint);
    }

    [Fact]
    public void ZeroMaturity_IsRejected()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            _calculator.Calculate(
                Parameters() with
                {
                    TimeToMaturity = 0
                }));
    }

    [Fact]
    public void ZeroVolatility_IsRejected()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            _calculator.Calculate(
                Parameters() with
                {
                    Volatility = 0
                }));
    }

    [Fact]
    public void NegativeVolatility_IsRejected()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            _calculator.Calculate(
                Parameters() with
                {
                    Volatility = -0.20
                }));
    }

    [Fact]
    public void NegativeRiskFreeRate_IsSupported()
    {
        var g = _calculator.Calculate(
            Parameters() with
            {
                RiskFreeRate = -0.02
            });

        Assert.True(double.IsFinite(g.Delta));
        Assert.True(double.IsFinite(g.Theta));
        Assert.True(double.IsFinite(g.Rho));
    }

    [Fact]
    public void PricingInputOverload_IsCorrect()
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

        var expected =
            _calculator.Calculate(Parameters());

        var actual =
            _calculator.Calculate(input, 0.20);

        Assert.Equal(expected, actual);
    }
}
