namespace EnergyVolatility.Pricing.Models;

public sealed record OptionPricingInput
{
    // Database identifiers
    public long OptionQuoteId { get; init; }

    public Guid MarketSnapshotId { get; init; }

    public string CollectionId { get; init; } = "";

    // Instrument information
    public string UnderlyingSymbol { get; init; } = "";

    public string ContractSymbol { get; init; } = "";

    public string OptionType { get; init; } = "";

    // Temporal information
    public DateTimeOffset ObservationTimestamp { get; init; }

    public DateTimeOffset? SpotQuoteTimestamp { get; init; }

    public DateOnly ExpirationDate { get; init; }

    public DateOnly RiskFreeCurveDate { get; init; }

    // Black-Scholes-Merton inputs
    public double SpotPrice { get; init; }

    public double StrikePrice { get; init; }

    public double TimeToMaturity { get; init; }

    public double RiskFreeRate { get; init; }

    public double DividendYield { get; init; }

    // Forward price
    public double ForwardPrice { get; init; }

    // Market prices
    public double BidPrice { get; init; }

    public double AskPrice { get; init; }

    public double MarketOptionPrice { get; init; }

    // Liquidity measures
    public double AbsoluteSpread { get; init; }

    public double RelativeSpread { get; init; }

    public long? Volume { get; init; }

    public long? OpenInterest { get; init; }

    // Moneyness measures
    public double SpotMoneyness { get; init; }

    public double ForwardMoneyness { get; init; }

    public double LogForwardMoneyness { get; init; }

    public bool IsOutOfTheMoney { get; init; }

    // Vendor-provided implied volatility
    public double? MarketImpliedVolatility { get; init; }

    // Modeling assumptions
    public bool IsDividendYieldAssumed { get; init; }
}
