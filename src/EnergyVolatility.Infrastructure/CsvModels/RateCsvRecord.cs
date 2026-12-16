using CsvHelper.Configuration.Attributes;

namespace EnergyVolatility.Infrastructure.CsvModels;

public sealed class RateCsvRecord
{
    [Name("curve_date")]
    public DateOnly CurveDate { get; set; }

    [Name("currency")]
    public string Currency { get; set; } = "";

    [Name("curve_type")]
    public string CurveType { get; set; } = "";

    [Name("tenor")]
    public string Tenor { get; set; } = "";

    [Name("tenor_years")]
    public double TenorInYears { get; set; }

    [Name("yield_percent")]
    public double? YieldPercent { get; set; }

    [Name("rate")]
    public double? InterestRate { get; set; }

    [Name("source")]
    public string Source { get; set; } = "";
}