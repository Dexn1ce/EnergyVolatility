using EnergyVolatility.Domain.Interfaces;
using EnergyVolatility.Pricing.Interfaces;

namespace EnergyVolatility.Application.Services;

public sealed class RiskFreeRateService
{
    private readonly IRateCurveRepository _repository;

    private readonly IInterestRateInterpolator _interpolator;

    public RiskFreeRateService(
        IRateCurveRepository repository,
        IInterestRateInterpolator interpolator)
    {
        _repository = repository;
        _interpolator = interpolator;
    }

    public async Task<(double Rate, DateOnly CurveDate)>
        GetRateAsync(
            DateTimeOffset observationTimestamp,
            double timeToMaturity,
            CancellationToken cancellationToken = default)
    {
        if (!double.IsFinite(timeToMaturity) ||
            timeToMaturity <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(timeToMaturity));
        }

        var easternTimeZone =
            TimeZoneInfo.FindSystemTimeZoneById(
                "America/New_York");

        var easternObservationTime =
            TimeZoneInfo.ConvertTime(
                observationTimestamp,
                easternTimeZone);

        var observationDate =
            DateOnly.FromDateTime(
                easternObservationTime.DateTime);

        // Conservative cutoff to avoid look-ahead bias.
        var cutoffDate = observationDate.AddDays(-1);

        var curve = await _repository.GetLatestCurveAsync(
            cutoffDate,
            cancellationToken: cancellationToken);

        if (curve is null)
        {
            throw new InvalidOperationException(
                $"No historical Treasury curve available " +
                $"on or before {cutoffDate:yyyy-MM-dd}.");
        }

        double rate = _interpolator.Interpolate(
            curve.Points,
            timeToMaturity);

        return (rate, curve.CurveDate);
    }
}
