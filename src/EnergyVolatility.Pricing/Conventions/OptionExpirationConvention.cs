namespace EnergyVolatility.Pricing.Conventions;

public static class OptionExpirationConvention
{
    private static readonly TimeZoneInfo EasternTimeZone =
        TimeZoneInfo.FindSystemTimeZoneById(
            "America/New_York");

    public static DateTimeOffset GetExpirationTimestamp(
        DateOnly expirationDate)
    {
        var localExpiration = expirationDate.ToDateTime(
            new TimeOnly(16, 0),
            DateTimeKind.Unspecified);

        var utcExpiration = TimeZoneInfo.ConvertTimeToUtc(
            localExpiration,
            EasternTimeZone);

        return new DateTimeOffset(utcExpiration);
    }

    public static double GetTimeToMaturity(
        DateTimeOffset observationTimestamp,
        DateOnly expirationDate)
    {
        var expirationTimestamp =
            GetExpirationTimestamp(expirationDate);

        return Actual365Fixed.YearFraction(
            observationTimestamp,
            expirationTimestamp);
    }
}
