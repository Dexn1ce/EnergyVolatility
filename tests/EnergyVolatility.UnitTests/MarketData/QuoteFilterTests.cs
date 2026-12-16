using Xunit;
using EnergyVolatility.Pricing.MarketData;
using EnergyVolatility.Pricing.Models;

namespace EnergyVolatility.UnitTests.MarketData;

public class QuoteFilterTests
{
    private readonly QuoteFilter _filter =
        new(QuoteFilterPresets.Exploratory);

    [Fact]
    public void ValidQuote_IsAccepted()
    {
        var result = _filter.Validate(4, 5, 0.5);

        Assert.True(result.IsValid);
        Assert.Equal(4.5, result.Midpoint!.Value, 10);
        Assert.Equal(1.0, result.AbsoluteSpread!.Value, 10);
        Assert.Equal(
            1.0 / 4.5,
            result.RelativeSpread!.Value,
            10);
    }

    [Theory]
    [InlineData(0, 0, "ZeroBidAndAsk")]
    [InlineData(0, 1, "ZeroBid")]
    [InlineData(5, 4, "CrossedQuote")]
    [InlineData(-1, 5, "NegativeQuote")]
    [InlineData(1, 5, "ExcessiveRelativeSpread")]
    [InlineData(0.001, 0.01, "BidBelowMinimum")]
    [InlineData(0.01, 0.02, "MidpointBelowMinimum")]
    [InlineData(double.NaN, 5, "NonFiniteQuote")]
    public void InvalidQuote_IsRejected(
        double bid,
        double ask,
        string expectedReason)
    {
        var result = _filter.Validate(bid, ask, 0.5);

        Assert.False(result.IsValid);
        Assert.Equal(expectedReason, result.RejectionReason);
    }

    [Fact]
    public void MissingBid_IsRejected()
    {
        var result = _filter.Validate(null, 5, 0.5);

        Assert.False(result.IsValid);
        Assert.Equal(
            "MissingBidOrAsk", result.RejectionReason);
    }

    [Theory]
    [InlineData(0, "InvalidMaturity")]
    [InlineData(-1, "InvalidMaturity")]
    [InlineData(0.001, "MaturityTooShort")]
    [InlineData(4, "MaturityTooLong")]
    public void InvalidMaturity_IsRejected(
        double maturity,
        string expectedReason)
    {
        var result = _filter.Validate(4, 5, maturity);

        Assert.False(result.IsValid);
        Assert.Equal(expectedReason, result.RejectionReason);
    }

    [Fact]
    public void MissingVolume_IsAcceptedByDefault()
    {
        var result = _filter.Validate(
            4, 5, 0.5, volume: null);

        Assert.True(result.IsValid);
    }

    [Fact]
    public void InsufficientVolume_IsRejected()
    {
        var filter = new QuoteFilter(
            new QuoteFilterSettings
            {
                MinimumVolume = 10
            });

        var result = filter.Validate(
            4, 5, 0.5, volume: 2);

        Assert.False(result.IsValid);
        Assert.Equal(
            "InsufficientVolume", result.RejectionReason);
    }

    [Fact]
    public void InsufficientOpenInterest_IsRejected()
    {
        var filter = new QuoteFilter(
            new QuoteFilterSettings
            {
                MinimumOpenInterest = 100
            });

        var result = filter.Validate(
            4, 5, 0.5, openInterest: 20);

        Assert.False(result.IsValid);
        Assert.Equal(
            "InsufficientOpenInterest",
            result.RejectionReason);
    }

    [Fact]
    public void StrictFilter_RejectsWideSpread()
    {
        var filter = new QuoteFilter(
            QuoteFilterPresets.Strict);

        var result = filter.Validate(4, 5, 0.5);

        Assert.False(result.IsValid);
        Assert.Equal(
            "ExcessiveRelativeSpread",
            result.RejectionReason);
    }

    [Fact]
    public void StandardFilter_AcceptsModerateSpread()
    {
        var filter = new QuoteFilter(
            QuoteFilterPresets.Standard);

        var result = filter.Validate(4, 5, 0.5);

        Assert.True(result.IsValid);
    }

    [Fact]
    public void InvalidSettings_ThrowException()
    {
        Assert.Throws<ArgumentException>(() =>
            new QuoteFilter(
                new QuoteFilterSettings
                {
                    MaximumRelativeSpread = -1
                }));
    }
}
