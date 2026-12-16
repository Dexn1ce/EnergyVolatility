namespace EnergyVolatility.Pricing.Models;

public static class QuoteFilterPresets
{
    public static QuoteFilterSettings Strict => new()
    {
        MaximumRelativeSpread = 0.10
    };

    public static QuoteFilterSettings Standard => new()
    {
        MaximumRelativeSpread = 0.30
    };

    public static QuoteFilterSettings Exploratory => new()
    {
        MaximumRelativeSpread = 0.50
    };
}
