namespace EnergyVolatility.Pricing.Models;

public sealed record QuoteValidationResult
{
    public bool IsValid { get; init; }

    public double? Midpoint { get; init; }

    public double? AbsoluteSpread { get; init; }

    public double? RelativeSpread { get; init; }

    public string? RejectionReason { get; init; }

    public static QuoteValidationResult Reject(string reason)
    {
        return new QuoteValidationResult
        {
            IsValid = false,
            RejectionReason = reason
        };
    }
}
