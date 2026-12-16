using EnergyVolatility.Pricing.Models;
using Xunit;

namespace EnergyVolatility.UnitTests.Solvers;

public sealed class ImpliedVolatilitySolverSettingsTests
{
    // -------------------------------------------------
    // Default configuration
    // -------------------------------------------------

    [Fact]
    public void DefaultSettings_HaveExpectedValues()
    {
        var settings = new ImpliedVolatilitySolverSettings();

        Assert.Equal(1.0, settings.InitialUpperVolatility);
        Assert.Equal(10.0, settings.MaximumVolatility);
        Assert.Equal(2.0, settings.BracketExpansionFactor);
        Assert.Equal(1e-10, settings.AbsolutePriceTolerance);
        Assert.Equal(1e-10, settings.RelativePriceTolerance);
        Assert.Equal(1e-8, settings.VolatilityTolerance);
        Assert.Equal(200, settings.MaximumIterations);
    }

    [Fact]
    public void DefaultSettings_PassValidation()
    {
        var settings = new ImpliedVolatilitySolverSettings();

        Exception? exception = Record.Exception(
            () => settings.Validate());

        Assert.Null(exception);
    }

    // -------------------------------------------------
    // Custom configuration
    // -------------------------------------------------

    [Fact]
    public void CustomSettings_PassValidation()
    {
        var settings = new ImpliedVolatilitySolverSettings
        {
            InitialUpperVolatility = 0.5,
            MaximumVolatility = 5.0,
            BracketExpansionFactor = 1.5,
            AbsolutePriceTolerance = 1e-12,
            RelativePriceTolerance = 1e-9,
            VolatilityTolerance = 1e-10,
            MaximumIterations = 300
        };

        Assert.Null(
            Record.Exception(() => settings.Validate()));
    }

    [Fact]
    public void WithExpression_DoesNotModifyOriginalSettings()
    {
        var original = new ImpliedVolatilitySolverSettings();

        var modified = original with
        {
            MaximumVolatility = 5.0,
            MaximumIterations = 300
        };

        Assert.Equal(10.0, original.MaximumVolatility);
        Assert.Equal(200, original.MaximumIterations);

        Assert.Equal(5.0, modified.MaximumVolatility);
        Assert.Equal(300, modified.MaximumIterations);

        modified.Validate();
    }

    // -------------------------------------------------
    // Initial upper volatility
    // -------------------------------------------------

    [Theory]
    [InlineData(0.0)]
    [InlineData(-1.0)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(double.NegativeInfinity)]
    public void InvalidInitialUpperVolatility_Throws(
        double value)
    {
        var settings = new ImpliedVolatilitySolverSettings
        {
            InitialUpperVolatility = value
        };

        var exception =
            Assert.Throws<ArgumentOutOfRangeException>(
                () => settings.Validate());

        Assert.Equal(
            nameof(settings.InitialUpperVolatility),
            exception.ParamName);
    }

    // -------------------------------------------------
    // Maximum volatility
    // -------------------------------------------------

    [Theory]
    [InlineData(0.5)]
    [InlineData(0.0)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(double.NegativeInfinity)]
    public void InvalidMaximumVolatility_Throws(
        double value)
    {
        var settings = new ImpliedVolatilitySolverSettings
        {
            MaximumVolatility = value
        };

        var exception =
            Assert.Throws<ArgumentOutOfRangeException>(
                () => settings.Validate());

        Assert.Equal(
            nameof(settings.MaximumVolatility),
            exception.ParamName);
    }

    // -------------------------------------------------
    // Bracket expansion factor
    // -------------------------------------------------

    [Theory]
    [InlineData(1.0)]
    [InlineData(0.5)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(double.NegativeInfinity)]
    public void InvalidBracketExpansionFactor_Throws(
        double value)
    {
        var settings = new ImpliedVolatilitySolverSettings
        {
            BracketExpansionFactor = value
        };

        var exception =
            Assert.Throws<ArgumentOutOfRangeException>(
                () => settings.Validate());

        Assert.Equal(
            nameof(settings.BracketExpansionFactor),
            exception.ParamName);
    }

    // -------------------------------------------------
    // Absolute price tolerance
    // -------------------------------------------------

    [Theory]
    [InlineData(-1e-10)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(double.NegativeInfinity)]
    public void InvalidAbsolutePriceTolerance_Throws(
        double value)
    {
        var settings = new ImpliedVolatilitySolverSettings
        {
            AbsolutePriceTolerance = value
        };

        var exception =
            Assert.Throws<ArgumentOutOfRangeException>(
                () => settings.Validate());

        Assert.Equal(
            nameof(settings.AbsolutePriceTolerance),
            exception.ParamName);
    }

    // -------------------------------------------------
    // Relative price tolerance
    // -------------------------------------------------

    [Theory]
    [InlineData(-1e-10)]
    [InlineData(1.0)]
    [InlineData(2.0)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(double.NegativeInfinity)]
    public void InvalidRelativePriceTolerance_Throws(
        double value)
    {
        var settings = new ImpliedVolatilitySolverSettings
        {
            RelativePriceTolerance = value
        };

        var exception =
            Assert.Throws<ArgumentOutOfRangeException>(
                () => settings.Validate());

        Assert.Equal(
            nameof(settings.RelativePriceTolerance),
            exception.ParamName);
    }

    // -------------------------------------------------
    // Combined price tolerances
    // -------------------------------------------------

    [Fact]
    public void BothPriceTolerancesZero_Throws()
    {
        var settings = new ImpliedVolatilitySolverSettings
        {
            AbsolutePriceTolerance = 0.0,
            RelativePriceTolerance = 0.0
        };

        Assert.Throws<ArgumentException>(
            () => settings.Validate());
    }

    [Fact]
    public void AbsoluteToleranceZero_IsValid()
    {
        var settings = new ImpliedVolatilitySolverSettings
        {
            AbsolutePriceTolerance = 0.0,
            RelativePriceTolerance = 1e-10
        };

        settings.Validate();
    }

    [Fact]
    public void RelativeToleranceZero_IsValid()
    {
        var settings = new ImpliedVolatilitySolverSettings
        {
            AbsolutePriceTolerance = 1e-10,
            RelativePriceTolerance = 0.0
        };

        settings.Validate();
    }

    // -------------------------------------------------
    // Volatility tolerance
    // -------------------------------------------------

    [Theory]
    [InlineData(0.0)]
    [InlineData(-1e-8)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(double.NegativeInfinity)]
    public void InvalidVolatilityTolerance_Throws(
        double value)
    {
        var settings = new ImpliedVolatilitySolverSettings
        {
            VolatilityTolerance = value
        };

        var exception =
            Assert.Throws<ArgumentOutOfRangeException>(
                () => settings.Validate());

        Assert.Equal(
            nameof(settings.VolatilityTolerance),
            exception.ParamName);
    }

    // -------------------------------------------------
    // Maximum iterations
    // -------------------------------------------------

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void InvalidMaximumIterations_Throws(
        int value)
    {
        var settings = new ImpliedVolatilitySolverSettings
        {
            MaximumIterations = value
        };

        var exception =
            Assert.Throws<ArgumentOutOfRangeException>(
                () => settings.Validate());

        Assert.Equal(
            nameof(settings.MaximumIterations),
            exception.ParamName);
    }

    // -------------------------------------------------
    // Effective price tolerance
    // -------------------------------------------------

    [Theory]
    [InlineData(0.0, 1e-10)]
    [InlineData(0.05, 1.05e-10)]
    [InlineData(1.0, 2e-10)]
    [InlineData(10.0, 1.1e-9)]
    [InlineData(100.0, 1.01e-8)]
    public void GetPriceTolerance_ReturnsExpectedValue(
        double marketPrice,
        double expected)
    {
        var settings = new ImpliedVolatilitySolverSettings();

        double actual =
            settings.GetPriceTolerance(marketPrice);

        double comparisonTolerance =
            Math.Abs(expected) * 1e-12;

        Assert.InRange(
            actual,
            expected - comparisonTolerance,
            expected + comparisonTolerance);
    }

    // -------------------------------------------------
    // Invalid market option price
    // -------------------------------------------------

    [Theory]
    [InlineData(-1.0)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(double.NegativeInfinity)]
    public void GetPriceTolerance_InvalidMarketPrice_Throws(
        double marketPrice)
    {
        var settings = new ImpliedVolatilitySolverSettings();

        var exception =
            Assert.Throws<ArgumentOutOfRangeException>(
                () => settings.GetPriceTolerance(marketPrice));

        Assert.Equal(
            "marketOptionPrice",
            exception.ParamName);
    }
}
