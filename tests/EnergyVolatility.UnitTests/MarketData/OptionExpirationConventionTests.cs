using Xunit;
using EnergyVolatility.Pricing.Conventions;

namespace EnergyVolatility.UnitTests.MarketData;

public class OptionExpirationConventionTests
{
    [Fact]
    public void WinterExpiration_UsesEasternStandardTime()
    {
        var result =
            OptionExpirationConvention.GetExpirationTimestamp(
                new DateOnly(2026, 12, 11));

        var expected = DateTimeOffset.Parse(
            "2026-12-11T21:00:00Z");

        Assert.Equal(expected, result);
    }

    [Fact]
    public void SummerExpiration_UsesEasternDaylightTime()
    {
        var result =
            OptionExpirationConvention.GetExpirationTimestamp(
                new DateOnly(2026, 7, 17));

        var expected = DateTimeOffset.Parse(
            "2026-07-17T20:00:00Z");

        Assert.Equal(expected, result);
    }

    [Fact]
    public void OneDayToExpiration_ReturnsOneOver365()
    {
        var observation = DateTimeOffset.Parse(
            "2026-12-10T21:00:00Z");

        double result =
            OptionExpirationConvention.GetTimeToMaturity(
                observation,
                new DateOnly(2026, 12, 11));

        Assert.Equal(1.0 / 365.0, result, 10);
    }

    [Fact]
    public void HalfDayToExpiration_ReturnsExpectedFraction()
    {
        var observation = DateTimeOffset.Parse(
            "2026-12-11T09:00:00Z");

        double result =
            OptionExpirationConvention.GetTimeToMaturity(
                observation,
                new DateOnly(2026, 12, 11));

        Assert.Equal(0.5 / 365.0, result, 10);
    }

    [Fact]
    public void ExpiredOption_ReturnsNegativeMaturity()
    {
        var observation = DateTimeOffset.Parse(
            "2026-12-12T21:00:00Z");

        double result =
            OptionExpirationConvention.GetTimeToMaturity(
                observation,
                new DateOnly(2026, 12, 11));

        Assert.True(result < 0);
    }
}
