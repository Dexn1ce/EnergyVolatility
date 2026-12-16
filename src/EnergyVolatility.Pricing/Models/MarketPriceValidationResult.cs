namespace EnergyVolatility.Pricing.Models;

public sealed record MarketPriceValidationResult
{
    public long OptionQuoteId { get; init; }

    public double MarketPrice { get; init; }

    public double LowerBound { get; init; }

    public double UpperBound { get; init; }

    public double PriceTolerance { get; init; }

    public MarketPriceValidationStatus Status { get; init; }

    public BidAskFeasibilityStatus BidAskStatus { get; init; }

    public double? FeasibleBid { get; init; }

    public double? FeasibleAsk { get; init; }

    public bool IsValidForImpliedVolatility =>
        Status == MarketPriceValidationStatus.Valid;

    public double DistanceBelowLowerBound =>
        Math.Max(LowerBound - MarketPrice, 0);

    public double DistanceAboveUpperBound =>
        Math.Max(MarketPrice - UpperBound, 0);
}
