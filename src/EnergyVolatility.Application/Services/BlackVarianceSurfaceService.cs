using Microsoft.EntityFrameworkCore;
using EnergyVolatility.Domain.Entities;
using EnergyVolatility.Infrastructure.Data;
using QLNet;

namespace EnergyVolatility.Application.Services;

public sealed class BlackVarianceSurfaceService
{
    private readonly VolatilityDbContext _dbContext;

    public BlackVarianceSurfaceService(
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

                Strike =
                    x.OptionQuote.OptionContract.StrikePrice,

                OptionType =
                    x.OptionQuote.OptionContract.OptionType,

                Spot =
                    x.OptionQuote.MarketSnapshot.UnderlyingPrice,

                ObservationTimestamp =
                    x.OptionQuote.MarketSnapshot
                        .ObservationTimestamp,

                Volatility =
                    x.CalculatedImpliedVolatility!.Value,

                TimeToMaturity =
                    x.TimeToMaturity!.Value,

                Rate = x.RiskFreeRate ?? 0.0,

                Dividend = x.DividendYield ?? 0.0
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

        double spot = quotes
            .OrderBy(x => x.ObservationTimestamp)
            .First().Spot;

        var slices = quotes
            .Where(x => x.ExpirationDate > referenceDate)
            .GroupBy(x => x.ExpirationDate)
            .Select(group => new
            {
                ExpirationDate = group.Key,

                Points = group
                    .GroupBy(x => x.Strike)
                    .Select(strikeGroup => strikeGroup
                        .OrderByDescending(x =>
                        {
                            double forward = x.Spot * Math.Exp(
                                (x.Rate - x.Dividend)
                                * x.TimeToMaturity);

                            return
                                (x.OptionType.Equals(
                                    "Call",
                                    StringComparison.OrdinalIgnoreCase)
                                    && x.Strike >= forward)
                                ||
                                (x.OptionType.Equals(
                                    "Put",
                                    StringComparison.OrdinalIgnoreCase)
                                    && x.Strike <= forward);
                        })
                        .ThenBy(x => x.OptionQuoteId)
                        .First())
                    .OrderBy(x => x.Strike)
                    .Select(x => (
                        Strike: x.Strike,
                        Volatility: x.Volatility))
                    .ToList()
            })
            .Where(x => x.Points.Count >= 5)
            .Where(x =>
            {
                // Reject maturities with insufficient
                // strike coverage around spot.

                var below = x.Points
                    .Where(p => p.Strike <= spot)
                    .Select(p => p.Strike)
                    .ToList();

                var above = x.Points
                    .Where(p => p.Strike >= spot)
                    .Select(p => p.Strike)
                    .ToList();

                if (below.Count == 0 || above.Count == 0)
                    return false;

                double gap = above.Min() - below.Max();

                return gap / spot <= 0.10;
            })
            .OrderBy(x => x.ExpirationDate)
            .ToList();

        if (slices.Count < 2)
            throw new InvalidOperationException(
                "Insufficient maturity coverage.");

        double minimumStrike = slices.Max(
            x => x.Points.First().Strike);

        double maximumStrike = slices.Min(
            x => x.Points.Last().Strike);

        if (minimumStrike >= maximumStrike)
            throw new InvalidOperationException(
                "No overlapping strike range.");

        // Eight equally spaced strike nodes.

        const int strikeCount = 8;

        var strikes = Enumerable
            .Range(0, strikeCount)
            .Select(i =>
                minimumStrike +
                (maximumStrike - minimumStrike)
                * i / (strikeCount - 1))
            .ToList();

        var dates = slices
            .Select(x => ToQLDate(x.ExpirationDate))
            .ToList();

        var matrix = new Matrix(
            strikes.Count,
            dates.Count);

        int interpolatedNodes = 0;

        for (int j = 0; j < slices.Count; j++)
        {
            var slice = slices[j];

            for (int i = 0; i < strikes.Count; i++)
            {
                double strike = strikes[i];

                matrix[i, j] = InterpolateVolatility(
                    slice.Points,
                    strike,
                    out bool interpolated);

                if (interpolated)
                    interpolatedNodes++;
            }
        }

        var surface = new BlackVarianceSurface(
            ToQLDate(referenceDate),
            new NullCalendar(),
            dates,
            strikes,
            matrix,
            new Actual365Fixed());

        var expirationDates = slices
            .Select(x => x.ExpirationDate)
            .ToList();

        var points = new List<object>();

        int decreasingVarianceIntervals = 0;

        foreach (double strike in strikes)
        {
            double previousVariance = 0.0;

            foreach (var expiration in expirationDates)
            {
                double t =
                    (expiration.DayNumber
                    - referenceDate.DayNumber) / 365.0;

                double volatility =
                    surface.blackVol(t, strike);

                double variance =
                    surface.blackVariance(t, strike);

                if (variance < previousVariance)
                    decreasingVarianceIntervals++;

                previousVariance = variance;

                points.Add(new
                {
                    ExpirationDate = expiration,
                    TimeToMaturity = t,
                    StrikePrice = strike,
                    Moneyness = strike / spot,
                    ImpliedVolatility = volatility,
                    TotalVariance = variance
                });
            }
        }

        const int denseStrikeCount = 50;
        const int denseMaturityCount = 100;

        double minimumTime =
            (expirationDates.First().DayNumber
            - referenceDate.DayNumber) / 365.0;

        double maximumTime =
            (expirationDates.Last().DayNumber
            - referenceDate.DayNumber) / 365.0;

        var densePoints = new List<object>(
            denseStrikeCount * denseMaturityCount);

        for (int i = 0; i < denseStrikeCount; i++)
        {
            double strike = i == denseStrikeCount - 1
                ? maximumStrike
                : minimumStrike
                    + (maximumStrike - minimumStrike)
                    * i / (denseStrikeCount - 1);

            for (int j = 0; j < denseMaturityCount; j++)
            {
                double t = j == denseMaturityCount - 1
                    ? maximumTime
                    : minimumTime
                        + (maximumTime - minimumTime)
                        * j / (denseMaturityCount - 1);

                double volatility =
                    surface.blackVol(t, strike);

                double variance =
                    surface.blackVariance(t, strike);

                densePoints.Add(new
                {
                    ExpirationDate = referenceDate
                        .ToDateTime(TimeOnly.MinValue)
                        .AddDays(t * 365.0),

                    TimeToMaturity = t,

                    StrikePrice = strike,

                    Moneyness = strike / spot,

                    ImpliedVolatility = volatility,

                    TotalVariance = variance
                });
            }
        }

        return new
        {
            CollectionId = collectionId,
            Ticker = ticker,
            ReferenceDate = referenceDate,
            SpotPrice = spot,

            InterpolationMethod = "BlackVarianceSurface",

            AvailableQuotes = quotes.Count,

            MaturityCount = dates.Count,
            StrikeCount = strikes.Count,

            MinimumStrike = minimumStrike,
            MaximumStrike = maximumStrike,

            MatrixNodeCount = strikes.Count * dates.Count,
            InterpolatedNodeCount = interpolatedNodes,

            DecreasingVarianceIntervals =
                decreasingVarianceIntervals,

            Strikes = strikes,
            ExpirationDates = expirationDates,
            Points = points,
            DenseStrikeCount = denseStrikeCount,
            DenseMaturityCount = denseMaturityCount,
            DensePointCount = densePoints.Count,
            DensePoints = densePoints
        };
    }

    private static double InterpolateVolatility(
        List<(double Strike, double Volatility)> points,
        double strike,
        out bool interpolated)
    {
        foreach (var point in points)
        {
            if (Math.Abs(point.Strike - strike) < 1e-10)
            {
                interpolated = false;
                return point.Volatility;
            }
        }

        for (int i = 1; i < points.Count; i++)
        {
            var left = points[i - 1];
            var right = points[i];

            if (strike > left.Strike &&
                strike < right.Strike)
            {
                double weight =
                    (strike - left.Strike) /
                    (right.Strike - left.Strike);

                double variance =
                    (1.0 - weight)
                    * left.Volatility * left.Volatility
                    +
                    weight
                    * right.Volatility * right.Volatility;

                interpolated = true;

                return Math.Sqrt(variance);
            }
        }

        throw new InvalidOperationException(
            $"Strike {strike} is outside the observed range.");
    }

    private static Date ToQLDate(DateOnly date)
    {
        return new Date(
            date.Day,
            (Month)date.Month,
            date.Year);
    }
}
