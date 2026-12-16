using EnergyVolatility.Pricing.Interfaces;
using EnergyVolatility.Pricing.Models;
using EnergyVolatility.Pricing.Models.BlackScholes;

namespace EnergyVolatility.Pricing.MarketData;

public sealed class MarketOptionPriceValidator
    : IMarketOptionPriceValidator
{
    private readonly double _absoluteTolerance;

    private readonly double _relativeTolerance;

    public MarketOptionPriceValidator(
        double absoluteTolerance = 1e-10,
        double relativeTolerance = 1e-10)
    {
        if (!double.IsFinite(absoluteTolerance) ||
            absoluteTolerance < 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(absoluteTolerance));
        }

        if (!double.IsFinite(relativeTolerance) ||
            relativeTolerance < 0 ||
            relativeTolerance >= 1)
        {
            throw new ArgumentOutOfRangeException(
                nameof(relativeTolerance));
        }

        _absoluteTolerance = absoluteTolerance;
        _relativeTolerance = relativeTolerance;
    }

    public MarketPriceValidationResult Validate(
        OptionPricingInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        if (!double.IsFinite(input.TimeToMaturity) ||
            input.TimeToMaturity <= 0)
        {
            return new MarketPriceValidationResult
            {
                OptionQuoteId = input.OptionQuoteId,
                MarketPrice = input.MarketOptionPrice,
                Status =
                    MarketPriceValidationStatus.InvalidMaturity,
                BidAskStatus =
                    BidAskFeasibilityStatus.InvalidQuote
            };
        }

        var bounds = EuropeanOptionPriceBounds.Calculate(
            input.OptionType,
            input.SpotPrice,
            input.StrikePrice,
            input.RiskFreeRate,
            input.DividendYield,
            input.TimeToMaturity);

        double lower = bounds.LowerBound;
        double upper = bounds.UpperBound;

        double tolerance =
            _absoluteTolerance +
            _relativeTolerance *
            Math.Max(Math.Abs(lower), Math.Abs(upper));

        var status = ClassifyMarketPrice(
            input.MarketOptionPrice,
            lower,
            upper,
            tolerance);

        var interval = ClassifyBidAsk(
            input.BidPrice,
            input.AskPrice,
            lower,
            upper);

        return new MarketPriceValidationResult
        {
            OptionQuoteId = input.OptionQuoteId,
            MarketPrice = input.MarketOptionPrice,
            LowerBound = lower,
            UpperBound = upper,
            PriceTolerance = tolerance,
            Status = status,
            BidAskStatus = interval.Status,
            FeasibleBid = interval.Bid,
            FeasibleAsk = interval.Ask
        };
    }

    private static MarketPriceValidationStatus
        ClassifyMarketPrice(
            double price,
            double lower,
            double upper,
            double tolerance)
    {
        if (!double.IsFinite(price) || price < 0)
        {
            return MarketPriceValidationStatus
                .InvalidMarketPrice;
        }

        if (price < lower - tolerance)
        {
            return MarketPriceValidationStatus
                .BelowLowerBound;
        }

        if (price > upper + tolerance)
        {
            return MarketPriceValidationStatus
                .AboveUpperBound;
        }

        if (upper - lower <= 2 * tolerance)
        {
            return MarketPriceValidationStatus
                .DegenerateBounds;
        }

        if (Math.Abs(price - lower) <= tolerance)
        {
            return MarketPriceValidationStatus
                .AtLowerBound;
        }

        if (Math.Abs(price - upper) <= tolerance)
        {
            return MarketPriceValidationStatus
                .AtUpperBound;
        }

        return MarketPriceValidationStatus.Valid;
    }

    private static (
        BidAskFeasibilityStatus Status,
        double? Bid,
        double? Ask)
        ClassifyBidAsk(
            double bid,
            double ask,
            double lower,
            double upper)
    {
        if (!double.IsFinite(bid) ||
            !double.IsFinite(ask) ||
            bid < 0 ||
            ask < bid)
        {
            return (
                BidAskFeasibilityStatus.InvalidQuote,
                null,
                null);
        }

        double feasibleBid = Math.Max(bid, lower);

        double feasibleAsk = Math.Min(ask, upper);

        // The endpoints themselves do not admit
        // a strictly positive finite implied volatility.

        if (feasibleBid > feasibleAsk ||
            feasibleAsk <= lower ||
            feasibleBid >= upper ||
            lower >= upper)
        {
            return (
                BidAskFeasibilityStatus.NoFeasiblePrice,
                null,
                null);
        }

        if (bid > lower && ask < upper)
        {
            return (
                BidAskFeasibilityStatus.FullyFeasible,
                feasibleBid,
                feasibleAsk);
        }

        return (
            BidAskFeasibilityStatus.PartiallyFeasible,
            feasibleBid,
            feasibleAsk);
    }
}
