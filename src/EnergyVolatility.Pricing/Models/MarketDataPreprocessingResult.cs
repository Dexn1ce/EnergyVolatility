namespace EnergyVolatility.Pricing.Models;

public sealed class MarketDataPreprocessingResult
{
    public string CollectionId { get; init; } = "";

    public DateTimeOffset StartedAt { get; init; }
        = DateTimeOffset.UtcNow;

    public DateTimeOffset? CompletedAt { get; private set; }

    public List<OptionPricingInput> AcceptedQuotes
        { get; } = new();

    public List<RejectedOptionQuote> RejectedQuotes
        { get; } = new();

    public int AcceptedCount => AcceptedQuotes.Count;

    public int RejectedCount => RejectedQuotes.Count;

    public int TotalQuotes =>
        AcceptedCount + RejectedCount;

    public double AcceptanceRate =>
        TotalQuotes == 0
            ? 0.0
            : (double)AcceptedCount / TotalQuotes;

    public TimeSpan? Duration =>
        CompletedAt.HasValue
            ? CompletedAt.Value - StartedAt
            : null;

    public Dictionary<string, int> RejectionSummary =>
        RejectedQuotes
            .GroupBy(x => x.RejectionReason)
            .ToDictionary(
                x => x.Key,
                x => x.Count());

    public Dictionary<string, int> AcceptedByUnderlying =>
        AcceptedQuotes
            .GroupBy(x => x.UnderlyingSymbol)
            .ToDictionary(
                x => x.Key,
                x => x.Count());

    public Dictionary<string, int> RejectedByUnderlying =>
        RejectedQuotes
            .GroupBy(x => x.UnderlyingSymbol)
            .ToDictionary(
                x => x.Key,
                x => x.Count());

    public void Complete()
    {
        CompletedAt ??= DateTimeOffset.UtcNow;
    }
}
