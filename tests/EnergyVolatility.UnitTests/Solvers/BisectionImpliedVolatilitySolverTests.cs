using EnergyVolatility.Pricing.Models;
using EnergyVolatility.Pricing.Models.BlackScholes;
using EnergyVolatility.Pricing.MarketData;
using EnergyVolatility.Pricing.Solvers;
using Xunit;

namespace EnergyVolatility.UnitTests.Solvers;

public sealed class BisectionImpliedVolatilitySolverTests
{
    private readonly BlackScholesPricer _pricer = new();

    private BisectionImpliedVolatilitySolver CreateSolver(
        ImpliedVolatilitySolverSettings? settings = null)
    {
        return new BisectionImpliedVolatilitySolver(
            _pricer,
            new MarketOptionPriceValidator(),
            settings);
    }

    private OptionPricingInput CreateInput(
        string optionType,
        double volatility,
        double strike = 100.0,
        double maturity = 1.0)
    {
        var input = new OptionPricingInput
        {
            OptionQuoteId = 1,
            UnderlyingSymbol = "XOM",
            OptionType = optionType,
            SpotPrice = 100.0,
            StrikePrice = strike,
            RiskFreeRate = 0.05,
            DividendYield = 0.0,
            TimeToMaturity = maturity
        };

        double price = _pricer.Price(
            BlackScholesParameters.FromPricingInput(
                input, volatility));

        return input with
        {
            MarketOptionPrice = price,
            BidPrice = price,
            AskPrice = price
        };
    }

    [Theory]
    [InlineData("CALL", 0.20, 100.0, 1.0)]
    [InlineData("PUT", 0.20, 100.0, 1.0)]
    [InlineData("CALL", 0.35, 110.0, 0.5)]
    [InlineData("PUT", 0.35, 90.0, 0.5)]
    [InlineData("CALL", 0.50, 90.0, 0.25)]
    [InlineData("PUT", 0.50, 110.0, 0.25)]
    [InlineData("CALL", 0.30, 100.0, 0.02)]
    [InlineData("PUT", 0.30, 100.0, 0.02)]
    public void Solve_RecoversKnownVolatility(
        string optionType,
        double expectedVolatility,
        double strike,
        double maturity)
    {
        var input = CreateInput(
            optionType,
            expectedVolatility,
            strike,
            maturity);

        var result = CreateSolver().Solve(input);

        Assert.True(result.IsConverged, result.FailureReason);

        Assert.NotNull(result.ImpliedVolatility);
        Assert.NotNull(result.AbsolutePricingError);
        Assert.NotNull(result.PriceTolerance);
        Assert.NotNull(result.VolatilityBracketWidth);

        Assert.InRange(
            result.ImpliedVolatility!.Value,
            expectedVolatility - 1e-8,
            expectedVolatility + 1e-8);

        Assert.True(
            result.AbsolutePricingError!.Value
            <= result.PriceTolerance!.Value);

        Assert.True(
            result.VolatilityBracketWidth!.Value <= 1e-8);
    }

    [Theory]
    [InlineData(1.5, 1)]
    [InlineData(3.2, 2)]
    [InlineData(9.0, 4)]
    public void Solve_ExpandsBracket(
        double expectedVolatility,
        int expectedExpansions)
    {
        var input = CreateInput(
            "CALL",
            expectedVolatility,
            maturity: 0.25);

        var result = CreateSolver().Solve(input);

        Assert.True(result.IsConverged, result.FailureReason);

        Assert.InRange(
            result.ImpliedVolatility!.Value,
            expectedVolatility - 1e-8,
            expectedVolatility + 1e-8);

        Assert.Equal(
            expectedExpansions,
            result.BracketExpansions);

        Assert.Equal(
            2 + result.BracketExpansions + result.Iterations,
            result.FunctionEvaluations);
    }

    [Fact]
    public void Solve_InvalidMarketPrice_IsRejected()
    {
        var input = CreateInput("CALL", 0.25) with
        {
            MarketOptionPrice = -1.0
        };

        var result = CreateSolver().Solve(input);

        Assert.False(result.IsConverged);
        Assert.Null(result.ImpliedVolatility);

        Assert.Equal(
            ImpliedVolatilityStatus.InvalidMarketPrice,
            result.Status);

        Assert.Equal(0, result.FunctionEvaluations);
    }

    [Fact]
    public void Solve_ZeroMaturity_IsRejected()
    {
        var input = CreateInput("CALL", 0.25) with
        {
            TimeToMaturity = 0.0
        };

        var result = CreateSolver().Solve(input);

        Assert.Equal(
            ImpliedVolatilityStatus.InvalidInput,
            result.Status);

        Assert.Null(result.ImpliedVolatility);
    }

    [Fact]
    public void Solve_RootOutsideMaximumVolatility_Fails()
    {
        var input = CreateInput("CALL", 3.0);

        var settings = new ImpliedVolatilitySolverSettings
        {
            MaximumVolatility = 2.0
        };

        var result = CreateSolver(settings).Solve(input);

        Assert.Equal(
            ImpliedVolatilityStatus.BracketNotFound,
            result.Status);

        Assert.Null(result.ImpliedVolatility);
    }

    [Fact]
    public void Solve_IterationLimitReached_Fails()
    {
        var input = CreateInput("CALL", 0.27);

        var settings = new ImpliedVolatilitySolverSettings
        {
            MaximumIterations = 1
        };

        var result = CreateSolver(settings).Solve(input);

        Assert.Equal(
            ImpliedVolatilityStatus.MaximumIterationsReached,
            result.Status);

        Assert.Null(result.ImpliedVolatility);
        Assert.NotNull(result.LastVolatilityEstimate);
        Assert.Equal(1, result.Iterations);
    }
}
