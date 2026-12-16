using EnergyVolatility.Domain.Entities;
using EnergyVolatility.Domain.Interfaces;
using EnergyVolatility.Pricing.Conventions;
using EnergyVolatility.Pricing.MarketData;
using EnergyVolatility.Pricing.Models;

namespace EnergyVolatility.Application.Services;

public sealed class MarketDataPreprocessingService
{
    private readonly IOptionQuoteRepository _repository;

    private readonly RiskFreeRateService _riskFreeRateService;

    public MarketDataPreprocessingService(
        IOptionQuoteRepository repository,
        RiskFreeRateService riskFreeRateService)
    {
        _repository = repository;
        _riskFreeRateService = riskFreeRateService;
    }

    public async Task<MarketDataPreprocessingResult>
        ProcessAsync(
            string collectionId,
            string? underlyingSymbol = null,
            MarketDataPreprocessingSettings? settings = null,
            CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(
            collectionId);

        settings ??= new MarketDataPreprocessingSettings();

        ValidateSettings(settings);

        var quoteFilter = new QuoteFilter(
            settings.QuoteFilterSettings);

        var result = new MarketDataPreprocessingResult
        {
            CollectionId = collectionId
        };

        var quotes = await _repository.GetQuotesAsync(
            collectionId,
            underlyingSymbol,
            cancellationToken);

        // Cache rates for observations with identical
        // valuation timestamps and maturities.
        var rateCache = new Dictionary<
            (DateTimeOffset Observation, double Maturity),
            (double Rate, DateOnly CurveDate)>();

        foreach (var quote in quotes)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var contract = quote.OptionContract;
            var snapshot = quote.MarketSnapshot;

            string symbol = contract.Underlying.Symbol;

            var observationTimestamp =
                new DateTimeOffset(
                    snapshot.ObservationTimestamp);

            double timeToMaturity =
                OptionExpirationConvention.GetTimeToMaturity(
                    observationTimestamp,
                    contract.ExpirationDate);

            var validation = quoteFilter.Validate(
                quote.BidPrice,
                quote.AskPrice,
                timeToMaturity,
                quote.Volume,
                quote.OpenInterest);

            if (!validation.IsValid)
            {
                result.RejectedQuotes.Add(
                    CreateRejectedQuote(
                        quote,
                        validation.RejectionReason
                            ?? "UnknownRejection"));

                continue;
            }

            if (!double.IsFinite(snapshot.UnderlyingPrice) ||
                snapshot.UnderlyingPrice <= 0)
            {
                result.RejectedQuotes.Add(
                    CreateRejectedQuote(
                        quote, "InvalidSpotPrice"));

                continue;
            }

            if (!double.IsFinite(contract.StrikePrice) ||
                contract.StrikePrice <= 0)
            {
                result.RejectedQuotes.Add(
                    CreateRejectedQuote(
                        quote, "InvalidStrikePrice"));

                continue;
            }

            if (!string.Equals(
                    contract.OptionType, "Call",
                    StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(
                    contract.OptionType, "Put",
                    StringComparison.OrdinalIgnoreCase))
            {
                result.RejectedQuotes.Add(
                    CreateRejectedQuote(
                        quote, "InvalidOptionType"));

                continue;
            }

            var cacheKey = (
                observationTimestamp,
                timeToMaturity);

            if (!rateCache.TryGetValue(
                    cacheKey, out var rateResult))
            {
                rateResult =
                    await _riskFreeRateService.GetRateAsync(
                        observationTimestamp,
                        timeToMaturity,
                        cancellationToken);

                rateCache[cacheKey] = rateResult;
            }

            double riskFreeRate = rateResult.Rate;

            double dividendYield =
                settings.DividendYieldOverrides.TryGetValue(
                    symbol, out double overrideYield)
                    ? overrideYield
                    : settings.DefaultDividendYield;

            double forwardPrice =
                ForwardPriceCalculator.Calculate(
                    snapshot.UnderlyingPrice,
                    riskFreeRate,
                    dividendYield,
                    timeToMaturity);

            double spotMoneyness =
                MoneynessCalculator.SpotMoneyness(
                    contract.StrikePrice,
                    snapshot.UnderlyingPrice);

            double forwardMoneyness =
                MoneynessCalculator.ForwardMoneyness(
                    contract.StrikePrice,
                    forwardPrice);

            double logForwardMoneyness =
                MoneynessCalculator.LogForwardMoneyness(
                    contract.StrikePrice,
                    forwardPrice);

            bool isOutOfTheMoney =
                MoneynessCalculator.IsOutOfTheMoney(
                    contract.OptionType,
                    contract.StrikePrice,
                    forwardPrice);

            var input = new OptionPricingInput
            {
                OptionQuoteId = quote.Id,

                MarketSnapshotId = snapshot.Id,

                CollectionId = snapshot.CollectionId,

                UnderlyingSymbol = symbol,

                ContractSymbol = contract.ContractSymbol,

                OptionType = contract.OptionType,

                ObservationTimestamp =
                    observationTimestamp,

                SpotQuoteTimestamp =
                    snapshot.SpotQuoteTimestamp.HasValue
                        ? new DateTimeOffset(
                            snapshot.SpotQuoteTimestamp.Value)
                        : null,

                ExpirationDate =
                    contract.ExpirationDate,

                RiskFreeCurveDate =
                    rateResult.CurveDate,

                SpotPrice =
                    snapshot.UnderlyingPrice,

                StrikePrice =
                    contract.StrikePrice,

                TimeToMaturity =
                    timeToMaturity,

                RiskFreeRate =
                    riskFreeRate,

                DividendYield =
                    dividendYield,

                ForwardPrice =
                    forwardPrice,

                BidPrice =
                    quote.BidPrice!.Value,

                AskPrice =
                    quote.AskPrice!.Value,

                MarketOptionPrice =
                    validation.Midpoint!.Value,

                AbsoluteSpread =
                    validation.AbsoluteSpread!.Value,

                RelativeSpread =
                    validation.RelativeSpread!.Value,

                Volume =
                    quote.Volume,

                OpenInterest =
                    quote.OpenInterest,

                SpotMoneyness =
                    spotMoneyness,

                ForwardMoneyness =
                    forwardMoneyness,

                LogForwardMoneyness =
                    logForwardMoneyness,

                IsOutOfTheMoney =
                    isOutOfTheMoney,

                MarketImpliedVolatility =
                    quote.MarketImpliedVolatility,

                IsDividendYieldAssumed = true
            };

            result.AcceptedQuotes.Add(input);
        }

        result.Complete();

        return result;
    }

    private static RejectedOptionQuote CreateRejectedQuote(
        OptionQuote quote,
        string reason)
    {
        return new RejectedOptionQuote
        {
            OptionQuoteId = quote.Id,

            MarketSnapshotId = quote.MarketSnapshotId,

            UnderlyingSymbol =
                quote.OptionContract.Underlying.Symbol,

            ContractSymbol =
                quote.OptionContract.ContractSymbol,

            OptionType =
                quote.OptionContract.OptionType,

            ExpirationDate =
                quote.OptionContract.ExpirationDate,

            StrikePrice =
                quote.OptionContract.StrikePrice,

            BidPrice =
                quote.BidPrice,

            AskPrice =
                quote.AskPrice,

            RejectionReason = reason
        };
    }

    private static void ValidateSettings(
        MarketDataPreprocessingSettings settings)
    {
        if (!double.IsFinite(settings.DefaultDividendYield) ||
            settings.DefaultDividendYield < 0)
        {
            throw new ArgumentException(
                "Invalid default dividend yield.");
        }

        foreach (var entry in settings.DividendYieldOverrides)
        {
            if (!double.IsFinite(entry.Value) ||
                entry.Value < 0)
            {
                throw new ArgumentException(
                    $"Invalid dividend yield for {entry.Key}.");
            }
        }
    }
}
