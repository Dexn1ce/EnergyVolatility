using EnergyVolatility.Pricing.Models;

namespace EnergyVolatility.Pricing.MarketData;

public sealed class QuoteFilter
{
    private readonly QuoteFilterSettings _settings;

    public QuoteFilter(QuoteFilterSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);

        if (!double.IsFinite(settings.MinimumBid) ||
            settings.MinimumBid <= 0 ||
            !double.IsFinite(settings.MinimumMidpoint) ||
            settings.MinimumMidpoint <= 0 ||
            !double.IsFinite(settings.MaximumRelativeSpread) ||
            settings.MaximumRelativeSpread < 0 ||
            settings.MaximumRelativeSpread > 2 ||
            !double.IsFinite(settings.MinimumTimeToMaturity) ||
            settings.MinimumTimeToMaturity <= 0 ||
            !double.IsFinite(settings.MaximumTimeToMaturity) ||
            settings.MaximumTimeToMaturity <
                settings.MinimumTimeToMaturity ||
            settings.MinimumVolume is < 0 ||
            settings.MinimumOpenInterest is < 0)
        {
            throw new ArgumentException(
                "Invalid quote filter settings.",
                nameof(settings));
        }

        _settings = settings;
    }

    public QuoteValidationResult Validate(
        double? bid,
        double? ask,
        double timeToMaturity,
        long? volume = null,
        long? openInterest = null)
    {
        if (!bid.HasValue || !ask.HasValue)
            return QuoteValidationResult.Reject(
                "MissingBidOrAsk");

        if (!double.IsFinite(bid.Value) ||
            !double.IsFinite(ask.Value))
            return QuoteValidationResult.Reject(
                "NonFiniteQuote");

        if (bid.Value < 0 || ask.Value < 0)
            return QuoteValidationResult.Reject(
                "NegativeQuote");

        if (bid.Value == 0 && ask.Value == 0)
            return QuoteValidationResult.Reject(
                "ZeroBidAndAsk");

        if (bid.Value == 0)
            return QuoteValidationResult.Reject(
                "ZeroBid");

        if (ask.Value < bid.Value)
            return QuoteValidationResult.Reject(
                "CrossedQuote");

        if (bid.Value < _settings.MinimumBid)
            return QuoteValidationResult.Reject(
                "BidBelowMinimum");

        if (!double.IsFinite(timeToMaturity) ||
            timeToMaturity <= 0)
            return QuoteValidationResult.Reject(
                "InvalidMaturity");

        if (timeToMaturity <
            _settings.MinimumTimeToMaturity)
            return QuoteValidationResult.Reject(
                "MaturityTooShort");

        if (timeToMaturity >
            _settings.MaximumTimeToMaturity)
            return QuoteValidationResult.Reject(
                "MaturityTooLong");

        double midpoint =
            MidpointPriceCalculator.Calculate(
                bid.Value, ask.Value);

        double absoluteSpread =
            MidpointPriceCalculator.AbsoluteSpread(
                bid.Value, ask.Value);

        double relativeSpread =
            MidpointPriceCalculator.RelativeSpread(
                bid.Value, ask.Value);

        if (midpoint < _settings.MinimumMidpoint)
            return QuoteValidationResult.Reject(
                "MidpointBelowMinimum");

        if (relativeSpread >
            _settings.MaximumRelativeSpread)
            return QuoteValidationResult.Reject(
                "ExcessiveRelativeSpread");

        if (_settings.MinimumVolume.HasValue &&
            (!volume.HasValue ||
             volume.Value < _settings.MinimumVolume.Value))
            return QuoteValidationResult.Reject(
                "InsufficientVolume");

        if (_settings.MinimumOpenInterest.HasValue &&
            (!openInterest.HasValue ||
             openInterest.Value <
                 _settings.MinimumOpenInterest.Value))
            return QuoteValidationResult.Reject(
                "InsufficientOpenInterest");

        return new QuoteValidationResult
        {
            IsValid = true,
            Midpoint = midpoint,
            AbsoluteSpread = absoluteSpread,
            RelativeSpread = relativeSpread
        };
    }
}
