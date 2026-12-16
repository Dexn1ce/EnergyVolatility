
namespace EnergyVolatility.Domain.Entities;

public class ImpliedVolatility
{
    public long Id { get; set; }

    public long OptionQuoteId { get; set; }

    public OptionQuote OptionQuote { get; set; } = null!;

    public double? CalculatedImpliedVolatility { get; set; }

    public double? MarketOptionPrice { get; set; }

    public double? ModelOptionPrice { get; set; }

    public double? RiskFreeRate { get; set; }

    public double? DividendYield { get; set; }

    public double? TimeToMaturity { get; set; }

    public double? Moneyness { get; set; }

    public double? PricingError { get; set; }

    public string CalculationStatus { get; set; } = "";

    public string? FailureReason { get; set; }

    public DateTime CalculationTimestamp { get; set; }
}

public class VolatilitySurface
{
    public long Id { get; set; }

    public int UnderlyingId { get; set; }

    public Underlying Underlying { get; set; } = null!;

    public DateTime ValuationTimestamp { get; set; }

    public string InterpolationMethod { get; set; }
        = "BlackVarianceSurface";

    public ICollection<VolatilitySurfacePoint> Points
        { get; set; } = new List<VolatilitySurfacePoint>();
}

public class VolatilitySurfacePoint
{
    public long Id { get; set; }

    public long VolatilitySurfaceId { get; set; }

    public VolatilitySurface VolatilitySurface
        { get; set; } = null!;

    public double StrikePrice { get; set; }

    public DateOnly ExpirationDate { get; set; }

    public double TimeToMaturity { get; set; }

    public double Moneyness { get; set; }

    public double ImpliedVolatility { get; set; }

    public double TotalVariance { get; set; }
}
