using EnergyVolatility.Infrastructure.CsvModels;

namespace EnergyVolatility.Infrastructure.Validation;

public static class OptionRecordValidator
{
    private static readonly HashSet<string> SupportedSymbols =
        new(StringComparer.OrdinalIgnoreCase)
        {
            "COP", "CVX", "MPC", "PSX",
            "VLO", "WMB", "XOM"
        };

    public static List<string> Validate(OptionCsvRecord record)
    {
        var errors = new List<string>();

        if (string.IsNullOrWhiteSpace(record.ContractSymbol))
            errors.Add("Missing contract symbol.");

        if (!SupportedSymbols.Contains(record.UnderlyingSymbol))
            errors.Add("Unsupported underlying symbol.");

        if (record.SnapshotId == Guid.Empty)
            errors.Add("Invalid snapshot identifier.");

        if (!double.IsFinite(record.StrikePrice) ||
            record.StrikePrice <= 0)
            errors.Add("Invalid strike price.");

        if (!double.IsFinite(record.SpotPrice) ||
            record.SpotPrice <= 0)
            errors.Add("Invalid underlying price.");

        if (!string.Equals(record.OptionType, "Call",
                StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(record.OptionType, "Put",
                StringComparison.OrdinalIgnoreCase))
            errors.Add("Invalid option type.");

        if (record.ExpirationDate == default)
            errors.Add("Missing expiration date.");

        if (record.CapturedAt == default)
            errors.Add("Missing observation timestamp.");

        if (!string.Equals(record.Currency, "USD",
                StringComparison.OrdinalIgnoreCase))
            errors.Add("Unsupported currency.");

        ValidatePrice(record.BidPrice, "Bid", errors);
        ValidatePrice(record.AskPrice, "Ask", errors);
        ValidatePrice(record.LastPrice, "Last price", errors);

        ValidateCount(record.Volume, "Volume", errors);
        ValidateCount(record.OpenInterest, "Open interest", errors);

        if (record.MarketImpliedVolatility is double iv &&
            (!double.IsFinite(iv) || iv < 0))
            errors.Add("Invalid market implied volatility.");

        return errors;
    }

    private static void ValidatePrice(
        double? value,
        string name,
        List<string> errors)
    {
        if (value.HasValue &&
            (!double.IsFinite(value.Value) || value.Value < 0))
        {
            errors.Add($"{name} is invalid.");
        }
    }

    private static void ValidateCount(
        decimal? value,
        string name,
        List<string> errors)
    {
        if (!value.HasValue)
            return;

        if (value.Value < 0 ||
            value.Value > long.MaxValue ||
            decimal.Truncate(value.Value) != value.Value)
        {
            errors.Add($"{name} must be a non-negative integer.");
        }
    }
}