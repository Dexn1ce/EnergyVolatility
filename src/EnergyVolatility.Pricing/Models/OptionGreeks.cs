namespace EnergyVolatility.Pricing.Models;

public sealed record OptionGreeks
{
    public double Delta { get; init; }

    public double Gamma { get; init; }

    public double Vega { get; init; }

    public double Theta { get; init; }

    public double Rho { get; init; }

    public double DividendRho { get; init; }

    public double VegaPerPercentagePoint =>
        Vega / 100.0;

    public double ThetaPerDay =>
        Theta / 365.0;

    public double RhoPerPercentagePoint =>
        Rho / 100.0;

    public double DividendRhoPerPercentagePoint =>
        DividendRho / 100.0;
}
