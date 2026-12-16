namespace EnergyVolatility.Pricing.Models;

public sealed record RejectedOptionQuote
{
    public long OptionQuoteId { get; init; }

    public Guid MarketSnapshotId { get; init; }

    public string UnderlyingSymbol { get; init; } = "";

    public string ContractSymbol { get; init; } = "";

    public string OptionType { get; init; } = "";

    public DateOnly ExpirationDate { get; init; }

    public double StrikePrice { get; init; }

    public double? BidPrice { get; init; }

    public double? AskPrice { get; init; }

    public string RejectionReason { get; init; } = "";
}
