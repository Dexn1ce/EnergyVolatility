using Microsoft.EntityFrameworkCore;
using EnergyVolatility.Domain.Entities;
using EnergyVolatility.Infrastructure.Data;

namespace EnergyVolatility.Application.Services;

public sealed class ImpliedVolatilityObservationService
{
    private readonly VolatilityDbContext _dbContext;

    public ImpliedVolatilityObservationService(
        VolatilityDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<object?> GetAsync(
        string collectionId,
        string ticker,
        CancellationToken cancellationToken = default)
    {
        ticker = ticker.Trim().ToUpperInvariant();

        var observations = await _dbContext
            .Set<ImpliedVolatility>()
            .AsNoTracking()
            .Where(x =>
                x.CalculationStatus == "Converged" &&
                x.CalculatedImpliedVolatility > 0 &&
                x.TimeToMaturity > 0 &&
                x.OptionQuote.MarketSnapshot.CollectionId
                    == collectionId &&
                x.OptionQuote.OptionContract.Underlying.Symbol
                    == ticker)
            .OrderBy(x =>
                x.OptionQuote.OptionContract.ExpirationDate)
            .ThenBy(x =>
                x.OptionQuote.OptionContract.StrikePrice)
            .ThenBy(x =>
                x.OptionQuote.OptionContract.OptionType)
            .ThenBy(x => x.OptionQuoteId)
            .Select(x => new
            {
                x.OptionQuoteId,

                ContractSymbol =
                    x.OptionQuote.OptionContract.ContractSymbol,

                OptionType =
                    x.OptionQuote.OptionContract.OptionType,

                ExpirationDate =
                    x.OptionQuote.OptionContract.ExpirationDate,

                StrikePrice =
                    x.OptionQuote.OptionContract.StrikePrice,

                SpotPrice =
                    x.OptionQuote.MarketSnapshot.UnderlyingPrice,

                ObservationTimestamp =
                    x.OptionQuote.MarketSnapshot.ObservationTimestamp,

                TimeToMaturity =
                    x.TimeToMaturity!.Value,

                Moneyness =
                    x.OptionQuote.OptionContract.StrikePrice /
                    x.OptionQuote.MarketSnapshot.UnderlyingPrice,

                ImpliedVolatility =
                    x.CalculatedImpliedVolatility!.Value,

                x.MarketOptionPrice,
                x.ModelOptionPrice,
                x.PricingError,

                BidPrice = x.OptionQuote.BidPrice,
                AskPrice = x.OptionQuote.AskPrice,

                x.RiskFreeRate,
                x.DividendYield,

                TotalVariance =
                    x.CalculatedImpliedVolatility!.Value *
                    x.CalculatedImpliedVolatility!.Value *
                    x.TimeToMaturity!.Value
            })
            .ToListAsync(cancellationToken);

        if (observations.Count == 0)
            return null;

        var expirationDates = observations
            .Select(x => x.ExpirationDate)
            .Distinct()
            .OrderBy(x => x)
            .ToList();

        var spotPrice = observations
            .OrderBy(x => x.ObservationTimestamp)
            .ThenBy(x => x.OptionQuoteId)
            .First()
            .SpotPrice;

        return new
        {
            CollectionId = collectionId,
            Ticker = ticker,
            SpotPrice = spotPrice,

            InterpolationMethod = "None",

            ObservationCount = observations.Count,

            MaturityCount = expirationDates.Count,

            CallCount = observations.Count(x =>
                x.OptionType.Equals(
                    "Call",
                    StringComparison.OrdinalIgnoreCase)),

            PutCount = observations.Count(x =>
                x.OptionType.Equals(
                    "Put",
                    StringComparison.OrdinalIgnoreCase)),

            MinimumImpliedVolatility = observations
                .Min(x => x.ImpliedVolatility),

            MaximumImpliedVolatility = observations
                .Max(x => x.ImpliedVolatility),

            AverageImpliedVolatility = observations
                .Average(x => x.ImpliedVolatility),

            MinimumStrike = observations
                .Min(x => x.StrikePrice),

            MaximumStrike = observations
                .Max(x => x.StrikePrice),

            ExpirationDates = expirationDates,

            Observations = observations
        };
    }
}
