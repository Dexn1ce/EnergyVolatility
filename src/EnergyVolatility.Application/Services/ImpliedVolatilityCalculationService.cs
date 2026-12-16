using Microsoft.EntityFrameworkCore;
using EnergyVolatility.Domain.Entities;
using EnergyVolatility.Infrastructure.Data;
using EnergyVolatility.Pricing.Interfaces;
using EnergyVolatility.Pricing.Models;

namespace EnergyVolatility.Application.Services;

public sealed class ImpliedVolatilityCalculationService
{
    private readonly MarketPriceValidationService _validationService;
    private readonly IImpliedVolatilitySolver _solver;
    private readonly VolatilityDbContext _dbContext;

    public ImpliedVolatilityCalculationService(
        MarketPriceValidationService validationService,
        IImpliedVolatilitySolver solver,
        VolatilityDbContext dbContext)
    {
        _validationService = validationService;
        _solver = solver;
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<ImpliedVolatilityResult>>
        CalculateAsync(
            string collectionId,
            string? underlyingSymbol = null,
            MarketDataPreprocessingSettings? settings = null,
            CancellationToken cancellationToken = default,
            bool persist = false)
    {
        var report = await _validationService.ValidateAsync(
            collectionId,
            underlyingSymbol,
            settings,
            cancellationToken);

        var eligibleQuotes = report.Quotes
            .Where(x => x.IsValidForImpliedVolatility)
            .ToList();

        var results = new List<ImpliedVolatilityResult>(
            eligibleQuotes.Count);

        var existingRecords =
            new Dictionary<long, ImpliedVolatility>();

        if (persist && eligibleQuotes.Count > 0)
        {
            var quoteIds = eligibleQuotes
                .Select(x => x.PricingInput.OptionQuoteId)
                .ToArray();

            existingRecords = await _dbContext
                .Set<ImpliedVolatility>()
                .Where(x => quoteIds.Contains(x.OptionQuoteId))
                .ToDictionaryAsync(
                    x => x.OptionQuoteId,
                    cancellationToken);
        }

        var calculationTimestamp = DateTime.UtcNow;

        foreach (var quote in eligibleQuotes)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var input = quote.PricingInput;

            var result = _solver.Solve(input);

            results.Add(result);

            if (!persist)
                continue;

            if (!existingRecords.TryGetValue(
                input.OptionQuoteId, out var entity))
            {
                entity = new ImpliedVolatility
                {
                    OptionQuoteId = input.OptionQuoteId
                };

                _dbContext.Set<ImpliedVolatility>().Add(entity);

                existingRecords.Add(
                    input.OptionQuoteId, entity);
            }

            entity.CalculatedImpliedVolatility =
                result.ImpliedVolatility;

            entity.MarketOptionPrice =
                result.MarketOptionPrice;

            entity.ModelOptionPrice =
                result.ModelOptionPrice;

            entity.RiskFreeRate =
                input.RiskFreeRate;

            entity.DividendYield =
                input.DividendYield;

            entity.TimeToMaturity =
                input.TimeToMaturity;

            entity.Moneyness =
                input.SpotMoneyness;

            entity.PricingError =
                result.PricingError;

            entity.CalculationStatus =
                result.Status.ToString();

            entity.FailureReason =
                result.FailureReason;

            entity.CalculationTimestamp =
                calculationTimestamp;
        }

        if (persist)
        {
            await _dbContext.SaveChangesAsync(
                cancellationToken);
        }

        return results;
    }
}
