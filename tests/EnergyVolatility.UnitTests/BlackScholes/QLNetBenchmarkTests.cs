using EnergyVolatility.Pricing.Models;
using EnergyVolatility.Pricing.Models.BlackScholes;
using EnergyVolatility.Pricing.Models.QLNet;
using Xunit;
using Xunit.Abstractions;

namespace EnergyVolatility.UnitTests.BlackScholes;

public class QLNetBenchmarkTests
{
    private readonly BlackScholesPricer
        _customPricer = new();

    private readonly BlackScholesGreeksCalculator
        _customGreeks = new();

    private readonly QLNetBlackScholesPricer
        _qlNetPricer = new();

    private readonly QLNetGreeksCalculator
        _qlNetGreeks = new();

    private readonly ITestOutputHelper _output;

    public QLNetBenchmarkTests(
        ITestOutputHelper output)
    {
        _output = output;
    }

    private static BlackScholesParameters Parameters()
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

    private static IEnumerable<BlackScholesParameters>
        BenchmarkGrid()
    {
        double[] strikes =
            { 70, 85, 100, 115, 130 };

        double[] maturities =
        {
            1.0 / 365,
            7.0 / 365,
            30.0 / 365,
            0.5,
            1.0,
            2.0
        };

        double[] volatilities =
            { 0.10, 0.20, 0.40, 0.80 };

        double[] rates =
            { -0.02, 0.0, 0.05 };

        double[] dividends =
            { 0.0, 0.02, 0.05 };

        string[] optionTypes =
            { "Call", "Put" };

        foreach (double strike in strikes)
        foreach (double maturity in maturities)
        foreach (double volatility in volatilities)
        foreach (double rate in rates)
        foreach (double dividend in dividends)
        foreach (string type in optionTypes)
        {
            yield return new BlackScholesParameters
            {
                OptionType = type,
                SpotPrice = 100,
                StrikePrice = strike,
                RiskFreeRate = rate,
                DividendYield = dividend,
                TimeToMaturity = maturity,
                Volatility = volatility
            };
        }
    }

    private static double AssertClose(
        double actual,
        double expected,
        string metric,
        BlackScholesParameters p,
        double absoluteTolerance = 1e-8,
        double relativeTolerance = 1e-8)
    {
        Assert.True(double.IsFinite(actual));
        Assert.True(double.IsFinite(expected));

        double error = Math.Abs(actual - expected);

        double tolerance =
            absoluteTolerance +
            relativeTolerance * Math.Abs(expected);

        Assert.True(
            error <= tolerance,
            $"{metric} benchmark failed. " +
            $"Actual={actual:G17}, " +
            $"Expected={expected:G17}, " +
            $"Error={error:G17}, " +
            $"Tolerance={tolerance:G17}, " +
            $"Parameters={p}");

        return error;
    }

    [Theory]
    [InlineData("Call")]
    [InlineData("Put")]
    public void ReferencePrice_MatchesQLNet(string type)
    {
        var p = Parameters() with
        {
            OptionType = type
        };

        AssertClose(
            _customPricer.Price(p),
            _qlNetPricer.Price(p),
            "Price",
            p);
    }

    [Theory]
    [InlineData("Call")]
    [InlineData("Put")]
    public void ReferenceGreeks_MatchQLNet(string type)
    {
        var p = Parameters() with
        {
            OptionType = type
        };

        var actual = _customGreeks.Calculate(p);

        var expected = _qlNetGreeks.Calculate(p);

        AssertClose(
            actual.Delta, expected.Delta, "Delta", p);

        AssertClose(
            actual.Gamma, expected.Gamma, "Gamma", p);

        AssertClose(
            actual.Vega, expected.Vega, "Vega", p);

        AssertClose(
            actual.Theta, expected.Theta, "Theta", p);

        AssertClose(
            actual.Rho, expected.Rho, "Rho", p);

        AssertClose(
            actual.DividendRho,
            expected.DividendRho,
            "DividendRho", p);
    }

    [Fact]
    public void PricingGrid_MatchesQLNet()
    {
        int count = 0;

        double maximumError = 0;

        foreach (var p in BenchmarkGrid())
        {
            double actual = _customPricer.Price(p);

            double expected = _qlNetPricer.Price(p);

            double error = AssertClose(
                actual, expected, "Price", p);

            maximumError =
                Math.Max(maximumError, error);

            count++;
        }

        Assert.Equal(2160, count);

        _output.WriteLine(
            $"Pricing combinations: {count}");

        _output.WriteLine(
            $"Maximum absolute price error: " +
            $"{maximumError:G17}");
    }

    [Fact]
    public void GreeksGrid_MatchesQLNet()
    {
        int count = 0;

        var maximumErrors =
            new Dictionary<string, double>
            {
                ["Delta"] = 0,
                ["Gamma"] = 0,
                ["Vega"] = 0,
                ["Theta"] = 0,
                ["Rho"] = 0,
                ["DividendRho"] = 0
            };

        foreach (var p in BenchmarkGrid())
        {
            var actual = _customGreeks.Calculate(p);

            var expected = _qlNetGreeks.Calculate(p);

            var comparisons =
                new (string Name, double Actual,
                     double Expected)[]
                {
                    ("Delta",
                     actual.Delta, expected.Delta),

                    ("Gamma",
                     actual.Gamma, expected.Gamma),

                    ("Vega",
                     actual.Vega, expected.Vega),

                    ("Theta",
                     actual.Theta, expected.Theta),

                    ("Rho",
                     actual.Rho, expected.Rho),

                    ("DividendRho",
                     actual.DividendRho,
                     expected.DividendRho)
                };

            foreach (var comparison in comparisons)
            {
                double error = AssertClose(
                    comparison.Actual,
                    comparison.Expected,
                    comparison.Name,
                    p);

                maximumErrors[comparison.Name] =
                    Math.Max(
                        maximumErrors[comparison.Name],
                        error);
            }

            count++;
        }

        Assert.Equal(2160, count);

        _output.WriteLine(
            $"Greeks combinations: {count}");

        foreach (var item in maximumErrors)
        {
            _output.WriteLine(
                $"{item.Key} maximum absolute error: " +
                $"{item.Value:G17}");
        }
    }

    [Theory]
    [InlineData("Call")]
    [InlineData("Put")]
    public void ZeroMaturity_AdaptersAgree(string type)
    {
        var p = Parameters() with
        {
            OptionType = type,
            SpotPrice = 110,
            TimeToMaturity = 0
        };

        Assert.Equal(
            _customPricer.Price(p),
            _qlNetPricer.Price(p),
            10);
    }

    [Theory]
    [InlineData("Call")]
    [InlineData("Put")]
    public void ZeroVolatility_AdaptersAgree(string type)
    {
        var p = Parameters() with
        {
            OptionType = type,
            Volatility = 0
        };

        Assert.Equal(
            _customPricer.Price(p),
            _qlNetPricer.Price(p),
            10);
    }

    [Theory]
    [InlineData("Call", 90, 0.30)]
    [InlineData("Call", 130, 0.40)]
    [InlineData("Call", 135, 0.50)]
    [InlineData("Call", 139, 0.60)]
    [InlineData("Put", 165, 0.25)]
    [InlineData("Put", 170, 0.35)]
    public void XomBasedParameters_MatchQLNet(
        string type,
        double strike,
        double volatility)
    {
        var p = new BlackScholesParameters
        {
            OptionType = type,
            SpotPrice = 163.31,
            StrikePrice = strike,
            RiskFreeRate = 0.043,
            DividendYield = 0,
            TimeToMaturity =
                0.004403658524701927,
            Volatility = volatility
        };

        AssertClose(
            _customPricer.Price(p),
            _qlNetPricer.Price(p),
            "XOM Price",
            p);

        var actual = _customGreeks.Calculate(p);

        var expected = _qlNetGreeks.Calculate(p);

        AssertClose(
            actual.Vega,
            expected.Vega,
            "XOM Vega",
            p);

        AssertClose(
            actual.Delta,
            expected.Delta,
            "XOM Delta",
            p);
    }

    [Fact]
    public void PricingInputOverload_MatchesCustomPricer()
    {
        var input = new OptionPricingInput
        {
            OptionType = "Call",
            SpotPrice = 100,
            StrikePrice = 100,
            RiskFreeRate = 0.05,
            DividendYield = 0.02,
            TimeToMaturity = 1
        };

        double volatility = 0.20;

        AssertClose(
            _customPricer.Price(input, volatility),
            _qlNetPricer.Price(input, volatility),
            "PricingInput",
            BlackScholesParameters.FromPricingInput(
                input, volatility));
    }
}
