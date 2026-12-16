using EnergyVolatility.Pricing.Conventions;

namespace EnergyVolatility.UnitTests.MarketData;

public class Actual365FixedTests
{
    [Fact]
    public void OneYear_ReturnsOne()
    {
        var start = new DateOnly(2026, 12, 10);
        var end = new DateOnly(2027, 12, 10);

        Assert.Equal(
            1.0,
            Actual365Fixed.YearFraction(start, end),
            12);
    }

    [Fact]
    public void OneDay_ReturnsOneOver365()
    {
        var start = new DateOnly(2026, 12, 10);
        var end = start.AddDays(1);

        Assert.Equal(
            1.0 / 365.0,
            Actual365Fixed.YearFraction(start, end),
            12);
    }

    [Fact]
    public void SameDate_ReturnsZero()
    {
        var date = new DateOnly(2026, 12, 10);

        Assert.Equal(
            0.0,
            Actual365Fixed.YearFraction(date, date));
    }

    [Fact]
    public void HalfDay_ReturnsFractionalYear()
    {
        var start = new DateTimeOffset(
            2026, 12, 10, 0, 0, 0, TimeSpan.Zero);

        var end = start.AddHours(12);

        Assert.Equal(
            0.5 / 365.0,
            Actual365Fixed.YearFraction(start, end),
            12);
    }

    [Fact]
    public void PastExpiration_ReturnsNegativeValue()
    {
        var start = new DateOnly(2026, 12, 10);

        Assert.True(
            Actual365Fixed.YearFraction(
                start, start.AddDays(-1)) < 0);
    }
}
