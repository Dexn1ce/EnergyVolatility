using EnergyVolatility.Pricing.Interfaces;
using EnergyVolatility.Pricing.Models;

namespace EnergyVolatility.Application.Services;

public sealed class MarketPriceValidationService
{
    private readonly MarketDataPreprocessingService
        _preprocessingService;

    private readonly IMarketOptionPriceValidator
        _priceValidator;

    public MarketPriceValidationService(
        MarketDataPreprocessingService preprocessingService,
        IMarketOptionPriceValidator priceValidator)
    {
        _preprocessingService = preprocessingService;
        _priceValidator = priceValidator;
    }

    public async Task<MarketPriceValidationReport>
        ValidateAsync(
            string collectionId,
            string? underlyingSymbol = null,
            MarketDataPreprocessingSettings? settings = null,
            CancellationToken cancellationToken = default)
    {
        DateTimeOffset startedAt =
            DateTimeOffset.UtcNow;

        var preprocessingResult =
            await _preprocessingService.ProcessAsync(
                collectionId,
                underlyingSymbol,
                settings,
                cancellationToken);

        var report = new MarketPriceValidationReport
        {
            CollectionId = collectionId,

            UnderlyingSymbol = underlyingSymbol?
                .Trim()
                .ToUpperInvariant(),

            StartedAt = startedAt,

            RawQuoteCount =
                preprocessingResult.TotalQuotes,

            PreprocessingRejectedCount =
                preprocessingResult.RejectedCount
        };

        foreach (var input in
                 preprocessingResult.AcceptedQuotes)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var validation =
                _priceValidator.Validate(input);

            report.Quotes.Add(
                new ValidatedOptionQuote
                {
                    PricingInput = input,
                    Validation = validation
                });
        }

        report.Complete();

        return report;
    }
}
