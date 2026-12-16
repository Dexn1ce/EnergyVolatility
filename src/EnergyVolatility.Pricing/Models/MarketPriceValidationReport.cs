namespace EnergyVolatility.Pricing.Models;

public sealed class MarketPriceValidationReport
{
    public string CollectionId { get; init; } = "";

    public string? UnderlyingSymbol { get; init; }

    public DateTimeOffset StartedAt { get; init; } =
        DateTimeOffset.UtcNow;

    public DateTimeOffset? CompletedAt
    {
        get;
        private set;
    }

    public int RawQuoteCount { get; init; }

    public int PreprocessingRejectedCount { get; init; }

    public List<ValidatedOptionQuote> Quotes
    {
        get;
    } = new();

    public int PreprocessedQuoteCount =>
        Quotes.Count;

    public int ValidCount =>
        Quotes.Count(x =>
            x.IsValidForImpliedVolatility);

    public int InvalidCount =>
        PreprocessedQuoteCount - ValidCount;

    public int ValidOutOfTheMoneyCount =>
        Quotes.Count(x =>
            x.IsValidOutOfTheMoney);

    public int ValidCallCount =>
        Quotes.Count(x =>
            x.IsValidForImpliedVolatility &&
            x.PricingInput.OptionType.Equals(
                "Call",
                StringComparison.OrdinalIgnoreCase));

    public int ValidPutCount =>
        Quotes.Count(x =>
            x.IsValidForImpliedVolatility &&
            x.PricingInput.OptionType.Equals(
                "Put",
                StringComparison.OrdinalIgnoreCase));

    public int InvalidMidpointWithFeasibleIntervalCount =>
        Quotes.Count(x =>
            !x.IsValidForImpliedVolatility &&
            (x.Validation.BidAskStatus ==
                BidAskFeasibilityStatus.FullyFeasible ||
             x.Validation.BidAskStatus ==
                BidAskFeasibilityStatus.PartiallyFeasible));

    public double ValidationAcceptanceRate =>
        PreprocessedQuoteCount == 0
            ? 0
            : (double)ValidCount /
                PreprocessedQuoteCount;

    public double OverallAcceptanceRate =>
        RawQuoteCount == 0
            ? 0
            : (double)ValidCount / RawQuoteCount;

    public Dictionary<string, int> ValidationSummary =>
        Quotes
            .GroupBy(x => x.Validation.Status.ToString())
            .ToDictionary(x => x.Key, x => x.Count());

    public Dictionary<string, int> BidAskSummary =>
        Quotes
            .GroupBy(x =>
                x.Validation.BidAskStatus.ToString())
            .ToDictionary(x => x.Key, x => x.Count());

    public Dictionary<string, int> ValidByUnderlying =>
        Quotes
            .Where(x => x.IsValidForImpliedVolatility)
            .GroupBy(x =>
                x.PricingInput.UnderlyingSymbol)
            .ToDictionary(x => x.Key, x => x.Count());

    public Dictionary<string, int> InvalidByUnderlying =>
        Quotes
            .Where(x => !x.IsValidForImpliedVolatility)
            .GroupBy(x =>
                x.PricingInput.UnderlyingSymbol)
            .ToDictionary(x => x.Key, x => x.Count());

    public Dictionary<string, int> ValidOtmByUnderlying =>
        Quotes
            .Where(x => x.IsValidOutOfTheMoney)
            .GroupBy(x =>
                x.PricingInput.UnderlyingSymbol)
            .ToDictionary(x => x.Key, x => x.Count());

    public TimeSpan? Duration =>
        CompletedAt.HasValue
            ? CompletedAt.Value - StartedAt
            : null;

    public void Complete()
    {
        CompletedAt ??= DateTimeOffset.UtcNow;
    }
}
