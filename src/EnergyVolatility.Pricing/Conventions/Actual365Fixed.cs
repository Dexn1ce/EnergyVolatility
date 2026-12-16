namespace EnergyVolatility.Pricing.Conventions;

public static class Actual365Fixed
{
    public static double YearFraction(
        DateOnly startDate,
        DateOnly endDate)
    {
        int actualDays =
            endDate.DayNumber - startDate.DayNumber;

        return actualDays / 365.0;
    }

    public static double YearFraction(
        DateTimeOffset startTime,
        DateTimeOffset endTime)
    {
        double actualDays =
            (endTime - startTime).TotalDays;

        return actualDays / 365.0;
    }
}
