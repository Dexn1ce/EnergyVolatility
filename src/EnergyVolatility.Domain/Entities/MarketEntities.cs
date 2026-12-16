
namespace EnergyVolatility.Domain.Entities;

public class Underlying
{
    public int Id { get; set; }

    public string Symbol { get; set; } = "";

    public string? CompanyName { get; set; }
}

public class OptionContract
{
    public long Id { get; set; }

    public int UnderlyingId { get; set; }

    public Underlying Underlying { get; set; } = null!;

    public string ContractSymbol { get; set; } = "";

    public double StrikePrice { get; set; }

    public DateOnly ExpirationDate { get; set; }

    public string OptionType { get; set; } = "";
}

public class MarketSnapshot
{
    public Guid Id { get; set; }

    public int UnderlyingId { get; set; }

    public Underlying Underlying { get; set; } = null!;

    public string CollectionId { get; set; } = "";

    public DateTime ObservationTimestamp { get; set; }

    public double UnderlyingPrice { get; set; }
    public DateTime? SpotQuoteTimestamp { get; set; }

}

public class OptionQuote
{
    public long Id { get; set; }

    public long OptionContractId { get; set; }

    public OptionContract OptionContract { get; set; } = null!;

    public Guid MarketSnapshotId { get; set; }

    public MarketSnapshot MarketSnapshot { get; set; } = null!;

    public double? BidPrice { get; set; }

    public double? AskPrice { get; set; }

    public double? LastPrice { get; set; }
    public DateTime? LastTradeTimestamp { get; set; }


    public long? Volume { get; set; }

    public long? OpenInterest { get; set; }

    public double? MarketImpliedVolatility { get; set; }
}

public class RateCurve
{
    public long Id { get; set; }

    public DateOnly CurveDate { get; set; }

    public string Currency { get; set; } = "USD";

    public string CurveType { get; set; } = "TreasuryParYield";

    public ICollection<RatePoint> Points { get; set; }
        = new List<RatePoint>();
}

public class RatePoint
{
    public long Id { get; set; }

    public long RateCurveId { get; set; }

    public RateCurve RateCurve { get; set; } = null!;

    public string Tenor { get; set; } = "";

    public double TenorInYears { get; set; }

    public double InterestRate { get; set; }
}
