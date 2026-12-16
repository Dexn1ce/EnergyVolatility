using EnergyVolatility.Infrastructure.CsvModels;

namespace EnergyVolatility.Infrastructure.Validation;

public static class RateRecordValidator
{
    public static List<string> Validate(RateCsvRecord record)
    {
        var errors = new List<string>();

        if (record.CurveDate == default)
            errors.Add("Missing curve date.");

        if (!string.Equals(record.Currency, "USD",
                StringComparison.OrdinalIgnoreCase))
            errors.Add("Unsupported currency.");

        if (string.IsNullOrWhiteSpace(record.CurveType))
            errors.Add("Missing curve type.");

        if (string.IsNullOrWhiteSpace(record.Tenor))
            errors.Add("Missing tenor.");

        if (!double.IsFinite(record.TenorInYears) ||
            record.TenorInYears <= 0)
            errors.Add("Invalid tenor maturity.");

        if (!record.InterestRate.HasValue ||
            !double.IsFinite(record.InterestRate.Value))
        {
            errors.Add("Missing or invalid interest rate.");
        }

        if (record.YieldPercent.HasValue &&
            record.InterestRate.HasValue)
        {
            double difference = Math.Abs(
                record.YieldPercent.Value / 100.0 -
                record.InterestRate.Value);

            if (!double.IsFinite(difference) || difference > 1e-8)
                errors.Add("Percentage and decimal yields disagree.");
        }

        return errors;
    }
}