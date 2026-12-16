using Microsoft.EntityFrameworkCore;
using EnergyVolatility.Domain.Entities;
using EnergyVolatility.Infrastructure.Data;
using QLNet;

namespace EnergyVolatility.Application.Services;

public sealed class BlackVarianceCurveService
{
    private readonly VolatilityDbContext _dbContext;

    public BlackVarianceCurveService(
        VolatilityDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<object> BuildAsync(
        string collectionId,
        string ticker,
        CancellationToken cancellationToken = default)
    {
        ticker = ticker.Trim().ToUpperInvariant();

        var quotes = await _dbContext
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
            .Select(x => new
            {
                x.OptionQuoteId,

                ExpirationDate =
                    x.OptionQuote.OptionContract.ExpirationDate,

                StrikePrice =
                    x.OptionQuote.OptionContract.StrikePrice,

                SpotPrice =
                    x.OptionQuote.MarketSnapshot.UnderlyingPrice,

                ObservationTimestamp =
                    x.OptionQuote.MarketSnapshot
                        .ObservationTimestamp,

                OptionType =
                    x.OptionQuote.OptionContract.OptionType,

                Volatility =
                    x.CalculatedImpliedVolatility!.Value,

                TimeToMaturity =
                    x.TimeToMaturity!.Value,

                RiskFreeRate =
                    x.RiskFreeRate ?? 0.0,

                DividendYield =
                    x.DividendYield ?? 0.0
            })
            .ToListAsync(cancellationToken);

        if (quotes.Count == 0)
            throw new InvalidOperationException(
                "No converged implied volatilities found.");

        var easternTimeZone =
            TimeZoneInfo.FindSystemTimeZoneById(
                "America/New_York");

        var referenceDate = DateOnly.FromDateTime(
            TimeZoneInfo.ConvertTimeFromUtc(
                DateTime.SpecifyKind(
                    quotes.Min(x => x.ObservationTimestamp),
                    DateTimeKind.Utc),
                easternTimeZone));

        var nodes = quotes
            .Where(x => x.ExpirationDate > referenceDate)
            .GroupBy(x => x.ExpirationDate)
            .Select(group => group
                .OrderBy(x => Math.Abs(
                    Math.Log(x.StrikePrice / x.SpotPrice)
                    - (x.RiskFreeRate - x.DividendYield)
                        * x.TimeToMaturity))
                .ThenBy(x => x.OptionQuoteId)
                .First())
            .OrderBy(x => x.ExpirationDate)
            .Select(x => new
            {
                x.OptionQuoteId,
                x.ExpirationDate,
                x.OptionType,
                x.StrikePrice,
                x.SpotPrice,
                x.Volatility,

                ForwardMoneyness =
                    x.StrikePrice /
                    (x.SpotPrice * Math.Exp(
                        (x.RiskFreeRate - x.DividendYield)
                        * x.TimeToMaturity)),

                TimeToMaturity =
                    (x.ExpirationDate.DayNumber
                    - referenceDate.DayNumber) / 365.0
            })
            .ToList();

        if (nodes.Count < 2)
            throw new InvalidOperationException(
                "At least two distinct maturities are required.");

        var dates = nodes
            .Select(x => ToQLDate(x.ExpirationDate))
            .ToList();

        var volatilities = nodes
            .Select(x => x.Volatility)
            .ToList();

        var totalVariances = nodes
            .Select(x =>
                x.Volatility * x.Volatility
                * x.TimeToMaturity)
            .ToList();

        int decreasingVarianceIntervals = 0;

        for (int i = 1; i < totalVariances.Count; i++)
        {
            if (totalVariances[i] < totalVariances[i - 1])
                decreasingVarianceIntervals++;
        }

        var curve = new BlackVarianceCurve(
            ToQLDate(referenceDate),
            dates,
            volatilities,
            new Actual365Fixed(),
            false);

        double maximumMaturity =
            nodes.Last().TimeToMaturity;

        var interpolatedCurve = Enumerable
            .Range(1, 100)
            .Select(i =>
            {
                double t = maximumMaturity * i / 100.0;

                return new
                {
                    TimeToMaturity = t,

                    ImpliedVolatility =
                        curve.blackVol(t, 0.0),

                    TotalVariance =
                        curve.blackVariance(t, 0.0)
                };
            })
            .ToList();

        return new
        {
            CollectionId = collectionId,
            Ticker = ticker,
            ReferenceDate = referenceDate,

            InterpolationMethod = "BlackVarianceCurve",

            AvailableQuotes = quotes.Count,
            MaturityCount = nodes.Count,

            IsTotalVarianceMonotonic =
                decreasingVarianceIntervals == 0,

            DecreasingVarianceIntervals =
                decreasingVarianceIntervals,

            ObservedNodes = nodes.Select(x => new
            {
                x.OptionQuoteId,
                x.ExpirationDate,
                x.OptionType,
                x.StrikePrice,
                x.SpotPrice,
                x.ForwardMoneyness,
                x.TimeToMaturity,

                ImpliedVolatility = x.Volatility,

                TotalVariance =
                    x.Volatility * x.Volatility
                    * x.TimeToMaturity
            }),

            InterpolatedCurve = interpolatedCurve
        };
    }

    private static Date ToQLDate(DateOnly date)
    {
        return new Date(
            date.Day,
            (Month)date.Month,
            date.Year);
    }
}
