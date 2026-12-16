using CsvHelper.Configuration.Attributes;

namespace EnergyVolatility.Infrastructure.CsvModels;

public sealed class OptionCsvRecord
{
    [Name("contractSymbol")]
    public string ContractSymbol { get; set; } = "";

    [Name("lastTradeDate")]
    public DateTimeOffset? LastTradeDate { get; set; }

    [Name("strike")]
    public double StrikePrice { get; set; }

    [Name("lastPrice")]
    public double? LastPrice { get; set; }

    [Name("bid")]
    public double? BidPrice { get; set; }

    [Name("ask")]
    public double? AskPrice { get; set; }

    [Name("volume")]
    public decimal? Volume { get; set; }

    [Name("openInterest")]
    public decimal? OpenInterest { get; set; }

    [Name("impliedVolatility")]
    public double? MarketImpliedVolatility { get; set; }

    [Name("inTheMoney")]
    public bool? InTheMoney { get; set; }

    [Name("contractSize")]
    public string ContractSize { get; set; } = "";

    [Name("currency")]
    public string Currency { get; set; } = "";

    [Name("snapshot_id")]
    public Guid SnapshotId { get; set; }

    [Name("underlying_symbol")]
    public string UnderlyingSymbol { get; set; } = "";

    [Name("expiration_date")]
    public DateOnly ExpirationDate { get; set; }

    [Name("option_type")]
    public string OptionType { get; set; } = "";

    [Name("spot_price")]
    public double SpotPrice { get; set; }

    [Name("captured_at")]
    public DateTimeOffset CapturedAt { get; set; }

    [Name("spot_quote_time")]
    public DateTimeOffset? SpotQuoteTime { get; set; }

    [Name("source")]
    public string Source { get; set; } = "";
}