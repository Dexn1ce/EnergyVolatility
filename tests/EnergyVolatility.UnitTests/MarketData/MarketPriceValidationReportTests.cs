using EnergyVolatility.Pricing.Models;
using Xunit;

namespace EnergyVolatility.UnitTests.MarketData;

public class MarketPriceValidationReportTests
{
    private static ValidatedOptionQuote Quote(
        string symbol = "XOM",
        string optionType = "Call",
        bool isOtm = true,
        MarketPriceValidationStatus status =
            MarketPriceValidationStatus.Valid,
        BidAskFeasibilityStatus bidAskStatus =
            BidAskFeasibilityStatus.FullyFeasible)
    {
        return new ValidatedOptionQuote
        {
            PricingInput = new OptionPricingInput
            {
                UnderlyingSymbol = symbol,
                OptionType = optionType,
                IsOutOfTheMoney = isOtm
            },
            Validation = new MarketPriceValidationResult
            {
                Status = status,
                BidAskStatus = bidAskStatus
            }
        };
    }

    private static MarketPriceValidationReport Report()
    {
        var report = new MarketPriceValidationReport
        {
            CollectionId = "test-collection",
            RawQuoteCount = 10,
            PreprocessingRejectedCount = 6
        };

        report.Quotes.Add(Quote());

        report.Quotes.Add(
            Quote("XOM", "Put"));

        report.Quotes.Add(
            Quote("VLO", "Call", false));

        report.Quotes.Add(
            Quote(
                "VLO",
                "Put",
                true,
                MarketPriceValidationStatus.BelowLowerBound,
                BidAskFeasibilityStatus.PartiallyFeasible));

        return report;
    }

    [Fact]
    public void EmptyReport_HasZeroCounts()
    {
        var report = new MarketPriceValidationReport();

        Assert.Equal(0, report.ValidCount);
        Assert.Equal(0, report.InvalidCount);
        Assert.Equal(0, report.PreprocessedQuoteCount);
    }

    [Fact]
    public void EmptyReport_HasZeroAcceptanceRates()
    {
        var report = new MarketPriceValidationReport();

        Assert.Equal(0, report.ValidationAcceptanceRate);
        Assert.Equal(0, report.OverallAcceptanceRate);
    }

    [Fact]
    public void QuoteCounts_AreCorrect()
    {
        var report = Report();

        Assert.Equal(4, report.PreprocessedQuoteCount);
        Assert.Equal(3, report.ValidCount);
        Assert.Equal(1, report.InvalidCount);
    }

    [Fact]
    public void RawQuoteAccounting_IsConsistent()
    {
        var report = Report();

        Assert.Equal(
            report.RawQuoteCount,
            report.PreprocessingRejectedCount +
            report.ValidCount +
            report.InvalidCount);
    }

    [Fact]
    public void ValidOtmCount_IsCorrect()
    {
        Assert.Equal(
            2, Report().ValidOutOfTheMoneyCount);
    }

    [Fact]
    public void CallAndPutCounts_AreCorrect()
    {
        var report = Report();

        Assert.Equal(2, report.ValidCallCount);
        Assert.Equal(1, report.ValidPutCount);
    }

    [Fact]
    public void ValidationAcceptanceRate_IsCorrect()
    {
        Assert.Equal(
            0.75,
            Report().ValidationAcceptanceRate,
            10);
    }

    [Fact]
    public void OverallAcceptanceRate_IsCorrect()
    {
        Assert.Equal(
            0.30,
            Report().OverallAcceptanceRate,
            10);
    }

    [Fact]
    public void ValidationSummary_IsCorrect()
    {
        var summary = Report().ValidationSummary;

        Assert.Equal(3, summary["Valid"]);
        Assert.Equal(1, summary["BelowLowerBound"]);
    }

    [Fact]
    public void BidAskSummary_IsCorrect()
    {
        var summary = Report().BidAskSummary;

        Assert.Equal(3, summary["FullyFeasible"]);
        Assert.Equal(1, summary["PartiallyFeasible"]);
    }

    [Fact]
    public void ValidByUnderlying_IsCorrect()
    {
        var summary = Report().ValidByUnderlying;

        Assert.Equal(2, summary["XOM"]);
        Assert.Equal(1, summary["VLO"]);
    }

    [Fact]
    public void InvalidByUnderlying_IsCorrect()
    {
        var summary = Report().InvalidByUnderlying;

        Assert.Equal(1, summary["VLO"]);
        Assert.False(summary.ContainsKey("XOM"));
    }

    [Fact]
    public void ValidOtmByUnderlying_IsCorrect()
    {
        var summary = Report().ValidOtmByUnderlying;

        Assert.Equal(2, summary["XOM"]);
        Assert.False(summary.ContainsKey("VLO"));
    }

    [Fact]
    public void InvalidMidpointWithFeasibleInterval_IsCounted()
    {
        Assert.Equal(
            1,
            Report()
                .InvalidMidpointWithFeasibleIntervalCount);
    }

    [Fact]
    public void InvalidOtmQuote_IsNotValidOtm()
    {
        var quote = Quote(
            status:
                MarketPriceValidationStatus.BelowLowerBound);

        Assert.True(quote.IsOutOfTheMoney);
        Assert.False(quote.IsValidOutOfTheMoney);
    }

    [Fact]
    public void ValidItmQuote_IsNotValidOtm()
    {
        var quote = Quote(isOtm: false);

        Assert.True(quote.IsValidForImpliedVolatility);
        Assert.False(quote.IsValidOutOfTheMoney);
    }

    [Fact]
    public void Complete_SetsCompletionTimestamp()
    {
        var report = Report();

        Assert.Null(report.CompletedAt);

        report.Complete();

        Assert.NotNull(report.CompletedAt);
        Assert.NotNull(report.Duration);

        Assert.True(
            report.Duration!.Value >= TimeSpan.Zero);
    }

    [Fact]
    public void Complete_IsIdempotent()
    {
        var report = Report();

        report.Complete();

        var firstCompletion = report.CompletedAt;

        report.Complete();

        Assert.Equal(
            firstCompletion,
            report.CompletedAt);
    }
}
