using Xunit;
using EnergyVolatility.Pricing.Models;

namespace EnergyVolatility.UnitTests.MarketData;

public class MarketDataPreprocessingResultTests
{
    [Fact]
    public void EmptyResult_ReturnsZeroCounts()
    {
        var result = new MarketDataPreprocessingResult();

        Assert.Equal(0, result.TotalQuotes);
        Assert.Equal(0, result.AcceptedCount);
        Assert.Equal(0, result.RejectedCount);
        Assert.Equal(0.0, result.AcceptanceRate);
    }

    [Fact]
    public void Counts_ReturnExpectedValues()
    {
        var result = new MarketDataPreprocessingResult();

        result.AcceptedQuotes.Add(new OptionPricingInput());
        result.AcceptedQuotes.Add(new OptionPricingInput());
        result.RejectedQuotes.Add(new RejectedOptionQuote());

        Assert.Equal(3, result.TotalQuotes);
        Assert.Equal(2, result.AcceptedCount);
        Assert.Equal(1, result.RejectedCount);
    }

    [Fact]
    public void AcceptanceRate_ReturnsExpectedRatio()
    {
        var result = new MarketDataPreprocessingResult();

        result.AcceptedQuotes.Add(new OptionPricingInput());
        result.RejectedQuotes.Add(new RejectedOptionQuote());

        Assert.Equal(0.5, result.AcceptanceRate, 10);
    }

    [Fact]
    public void RejectionSummary_GroupsByReason()
    {
        var result = new MarketDataPreprocessingResult();

        result.RejectedQuotes.Add(new RejectedOptionQuote
        {
            RejectionReason = "ZeroBid"
        });

        result.RejectedQuotes.Add(new RejectedOptionQuote
        {
            RejectionReason = "ZeroBid"
        });

        result.RejectedQuotes.Add(new RejectedOptionQuote
        {
            RejectionReason = "ExcessiveRelativeSpread"
        });

        Assert.Equal(2, result.RejectionSummary["ZeroBid"]);

        Assert.Equal(
            1,
            result.RejectionSummary["ExcessiveRelativeSpread"]);
    }

    [Fact]
    public void AcceptedByUnderlying_GroupsCorrectly()
    {
        var result = new MarketDataPreprocessingResult();

        result.AcceptedQuotes.Add(new OptionPricingInput
        {
            UnderlyingSymbol = "XOM"
        });

        result.AcceptedQuotes.Add(new OptionPricingInput
        {
            UnderlyingSymbol = "XOM"
        });

        result.AcceptedQuotes.Add(new OptionPricingInput
        {
            UnderlyingSymbol = "CVX"
        });

        Assert.Equal(2, result.AcceptedByUnderlying["XOM"]);
        Assert.Equal(1, result.AcceptedByUnderlying["CVX"]);
    }

    [Fact]
    public void RejectedByUnderlying_GroupsCorrectly()
    {
        var result = new MarketDataPreprocessingResult();

        result.RejectedQuotes.Add(new RejectedOptionQuote
        {
            UnderlyingSymbol = "COP"
        });

        result.RejectedQuotes.Add(new RejectedOptionQuote
        {
            UnderlyingSymbol = "COP"
        });

        Assert.Equal(2, result.RejectedByUnderlying["COP"]);
    }

    [Fact]
    public void Complete_SetsCompletionTimestamp()
    {
        var result = new MarketDataPreprocessingResult();

        Assert.Null(result.CompletedAt);
        Assert.Null(result.Duration);

        result.Complete();

        Assert.NotNull(result.CompletedAt);
        Assert.NotNull(result.Duration);

        Assert.True(result.Duration!.Value >= TimeSpan.Zero);
    }

    [Fact]
    public void Complete_CalledTwice_PreservesTimestamp()
    {
        var result = new MarketDataPreprocessingResult();

        result.Complete();

        var firstCompletion = result.CompletedAt;

        result.Complete();

        Assert.Equal(firstCompletion, result.CompletedAt);
    }
}
