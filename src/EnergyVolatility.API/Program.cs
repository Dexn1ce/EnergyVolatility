using System.Text.Json;
using EnergyVolatility.Application.Services;
using EnergyVolatility.Domain.Interfaces;
using EnergyVolatility.Infrastructure.Data;
using EnergyVolatility.Infrastructure.Importers;
using EnergyVolatility.Pricing.Interfaces;
using EnergyVolatility.Pricing.MarketData;
using EnergyVolatility.Pricing.Models;
using EnergyVolatility.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;

bool migrate = args.Contains("--migrate");

bool importData = args.Contains("--import-data");

var hostArgs = migrate || importData
    ? Array.Empty<string>()
    : args;

var builder = WebApplication.CreateBuilder(hostArgs);

var connectionString =
    builder.Configuration.GetConnectionString(
        "DefaultConnection")
    ?? throw new InvalidOperationException(
        "Database connection string is missing.");

builder.Services.AddDbContext<VolatilityDbContext>(
    options => options.UseNpgsql(connectionString));

// Register market data importers.

builder.Services.AddScoped<
    IOptionsDataImporter,
    OptionsDataImporter>();

builder.Services.AddScoped<
    IRateCurveImporter,
    RateCurveImporter>();

builder.Services.AddSingleton<
    IInterestRateInterpolator,
    RiskFreeRateInterpolator>();

builder.Services.AddScoped<
    IOptionQuoteRepository,
    OptionQuoteRepository>();

builder.Services.AddScoped<
    MarketDataPreprocessingService>();


builder.Services.AddScoped<
    IRateCurveRepository,
    RateCurveRepository>();

builder.Services.AddScoped<RiskFreeRateService>();


builder.Services.AddScoped<MarketDataImportService>();

builder.Services.AddScoped<IRateCurveRepository, RateCurveRepository>();

builder.Services.AddSingleton<IMarketOptionPriceValidator>(
    _ => new MarketOptionPriceValidator());
builder.Services.AddScoped<MarketPriceValidationService>();

builder.Services.AddSingleton<IOptionPricer, EnergyVolatility.Pricing.Models.BlackScholes.BlackScholesPricer>();
builder.Services.AddSingleton<IImpliedVolatilitySolver, EnergyVolatility.Pricing.Solvers.BisectionImpliedVolatilitySolver>();
builder.Services.AddScoped<ImpliedVolatilityCalculationService>();

builder.Services.AddScoped<BlackVarianceCurveService>();

builder.Services.AddScoped<BlackVarianceSurfaceService>();


builder.Services.AddScoped<ImpliedVolatilityObservationService>();

var app = builder.Build();

// Database migration command.

if (migrate)
{
    using var scope = app.Services.CreateScope();

    var db = scope.ServiceProvider
        .GetRequiredService<VolatilityDbContext>();

    await db.Database.MigrateAsync();

    Console.WriteLine("Database migrations completed.");

    return;
}

// Market data ingestion command.

if (importData)
{
    int commandIndex = Array.IndexOf(args, "--import-data");

    if (args.Length <= commandIndex + 2)
    {
        Console.Error.WriteLine(
            "Usage: --import-data <options.csv> <rates.csv>");

        Environment.ExitCode = 1;

        return;
    }

    string optionsFile = args[commandIndex + 1];

    string ratesFile = args[commandIndex + 2];

    using var scope = app.Services.CreateScope();

    var importer = scope.ServiceProvider
        .GetRequiredService<MarketDataImportService>();

    var results = await importer.ImportAsync(
        optionsFile,
        ratesFile);

    var jsonOptions = new JsonSerializerOptions
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    Console.WriteLine(
        JsonSerializer.Serialize(results, jsonOptions));

    Environment.ExitCode =
        results.All(x => x.IsSuccessful) ? 0 : 1;

    return;
}

// Serve frontend files.

app.UseDefaultFiles();

app.UseStaticFiles();

// Health check endpoint.

app.MapGet("/health", async (
    VolatilityDbContext db) =>
{
    bool connected =
        await db.Database.CanConnectAsync();

    return connected
        ? Results.Ok(new
        {
            status = "healthy",
            database = "connected"
        })
        : Results.StatusCode(503);
});

// Retrieve underlying securities.

app.MapGet("/api/underlyings", async (
    VolatilityDbContext db) =>
{
    return await db.Underlyings
        .AsNoTracking()
        .OrderBy(x => x.Symbol)
        .Select(x => new
        {
            x.Id,
            x.Symbol,
            x.CompanyName
        })
        .ToListAsync();
});

// Retrieve available expiration dates.

app.MapGet("/api/expirations/{ticker}", async (
    string ticker,
    VolatilityDbContext db) =>
{
    ticker = ticker.ToUpperInvariant();

    return await db.OptionContracts
        .AsNoTracking()
        .Where(x => x.Underlying.Symbol == ticker)
        .Select(x => x.ExpirationDate)
        .Distinct()
        .OrderBy(x => x)
        .ToListAsync();
});

app.MapGet(
    "/api/collections",
    async (
        IOptionQuoteRepository repository,
        CancellationToken cancellationToken) =>
    {
        return await repository.GetCollectionIdsAsync(
            cancellationToken);
    });

app.MapGet(
    "/api/preprocessing/{collectionId}",
    async (
        string collectionId,
        string? ticker,
        string? preset,
        MarketDataPreprocessingService service,
        CancellationToken cancellationToken) =>
    {
        var filterSettings =
            (preset ?? "standard").ToLowerInvariant() switch
            {
                "strict" => QuoteFilterPresets.Strict,

                "exploratory" =>
                    QuoteFilterPresets.Exploratory,

                "standard" => QuoteFilterPresets.Standard,

                _ => null
            };

        if (filterSettings is null)
        {
            return Results.BadRequest(
                "Preset must be strict, standard or exploratory.");
        }

        var settings =
            new MarketDataPreprocessingSettings
            {
                QuoteFilterSettings = filterSettings
            };

        var result = await service.ProcessAsync(
            collectionId,
            ticker,
            settings,
            cancellationToken);

        if (result.TotalQuotes == 0)
        {
            return Results.NotFound(
                "No option quotes found.");
        }

        return Results.Ok(new
        {
            result.CollectionId,

            Ticker = ticker,

            Preset = preset ?? "standard",

            result.TotalQuotes,

            result.AcceptedCount,

            result.RejectedCount,

            result.AcceptanceRate,

            result.RejectionSummary,

            result.AcceptedByUnderlying,

            result.RejectedByUnderlying,

            DurationMilliseconds =
                result.Duration?.TotalMilliseconds,

            AcceptedSample =
                result.AcceptedQuotes.Take(5),

            RejectedSample =
                result.RejectedQuotes.Take(5)
        });
    });

app.MapGet(
    "/api/price-validation/{collectionId}",
    async (
        string collectionId,
        string? ticker,
        string? preset,
        int? sampleSize,
        MarketPriceValidationService service,
        CancellationToken cancellationToken) =>
{
    string selectedPreset =
        (preset ?? "standard")
            .Trim()
            .ToLowerInvariant();

    var filterSettings = selectedPreset switch
    {
        "strict" => QuoteFilterPresets.Strict,

        "standard" => QuoteFilterPresets.Standard,

        "exploratory" =>
            QuoteFilterPresets.Exploratory,

        _ => null
    };

    if (filterSettings is null)
    {
        return Results.BadRequest(
            "Preset must be strict, standard or exploratory.");
    }

    int limit = sampleSize ?? 5;

    if (limit < 0 || limit > 100)
    {
        return Results.BadRequest(
            "Sample size must be between 0 and 100.");
    }

    var settings =
        new MarketDataPreprocessingSettings
        {
            QuoteFilterSettings = filterSettings
        };

    var report = await service.ValidateAsync(
        collectionId,
        ticker,
        settings,
        cancellationToken);

    if (report.RawQuoteCount == 0)
    {
        return Results.NotFound(
            "No option quotes found.");
    }

    var maturityCoverage = report.Quotes
        .GroupBy(x => new
        {
            x.PricingInput.UnderlyingSymbol,
            x.PricingInput.ExpirationDate
        })
        .OrderBy(x => x.Key.UnderlyingSymbol)
        .ThenBy(x => x.Key.ExpirationDate)
        .Select(x => new
        {
            x.Key.UnderlyingSymbol,

            x.Key.ExpirationDate,

            PreprocessedCount = x.Count(),

            ValidCount = x.Count(q =>
                q.IsValidForImpliedVolatility),

            ValidOtmCount = x.Count(q =>
                q.IsValidOutOfTheMoney),

            UniqueValidStrikes = x
                .Where(q =>
                    q.IsValidForImpliedVolatility)
                .Select(q =>
                    q.PricingInput.StrikePrice)
                .Distinct()
                .Count(),

            UniqueValidOtmStrikes = x
                .Where(q =>
                    q.IsValidOutOfTheMoney)
                .Select(q =>
                    q.PricingInput.StrikePrice)
                .Distinct()
                .Count()
        })
        .ToList();

    return Results.Ok(new
    {
        report.CollectionId,

        Ticker = report.UnderlyingSymbol,

        Preset = selectedPreset,

        report.RawQuoteCount,

        report.PreprocessingRejectedCount,

        report.PreprocessedQuoteCount,

        report.ValidCount,

        report.InvalidCount,

        report.ValidOutOfTheMoneyCount,

        report.ValidCallCount,

        report.ValidPutCount,

        report.InvalidMidpointWithFeasibleIntervalCount,

        report.ValidationAcceptanceRate,

        report.OverallAcceptanceRate,

        report.ValidationSummary,

        report.BidAskSummary,

        report.ValidByUnderlying,

        report.InvalidByUnderlying,

        report.ValidOtmByUnderlying,

        MaturityCoverage = maturityCoverage,

        DurationMilliseconds =
            report.Duration?.TotalMilliseconds,

        ValidSample = report.Quotes
            .Where(x =>
                x.IsValidForImpliedVolatility)
            .Take(limit),

        InvalidSample = report.Quotes
            .Where(x =>
                !x.IsValidForImpliedVolatility)
            .Take(limit)
    });
});



app.MapGet("/api/implied-volatility/{collectionId}",
    async (
        string collectionId,
        string? ticker,
        string? preset,
        int? sampleSize,
        ImpliedVolatilityCalculationService service,
        CancellationToken cancellationToken) =>
{
    string selectedPreset =
        (preset ?? "standard").Trim().ToLowerInvariant();

    var filterSettings = selectedPreset switch
    {
        "strict" => QuoteFilterPresets.Strict,
        "standard" => QuoteFilterPresets.Standard,
        "exploratory" => QuoteFilterPresets.Exploratory,
        _ => null
    };

    if (filterSettings is null)
        return Results.BadRequest(
            "Preset must be strict, standard or exploratory.");

    int limit = sampleSize ?? 5;

    if (limit < 0 || limit > 100)
        return Results.BadRequest(
            "Sample size must be between 0 and 100.");

    var settings = new MarketDataPreprocessingSettings
    {
        QuoteFilterSettings = filterSettings
    };

    var stopwatch = System.Diagnostics.Stopwatch.StartNew();

    var results = await service.CalculateAsync(
        collectionId,
        ticker,
        settings,
        cancellationToken);

    stopwatch.Stop();

    var successful = results
        .Where(x => x.IsConverged)
        .ToList();

    var failed = results
        .Where(x => !x.IsConverged)
        .ToList();

    return Results.Ok(new
    {
        CollectionId = collectionId,
        Ticker = ticker,
        Preset = selectedPreset,

        TotalCandidates = results.Count,
        SuccessfulCount = successful.Count,
        FailedCount = failed.Count,

        ConvergenceRate = results.Count == 0
            ? 0.0
            : (double)successful.Count / results.Count,

        MinimumImpliedVolatility = successful.Count == 0
            ? (double?)null
            : successful.Min(x => x.ImpliedVolatility),

        MaximumImpliedVolatility = successful.Count == 0
            ? (double?)null
            : successful.Max(x => x.ImpliedVolatility),

        AverageImpliedVolatility = successful.Count == 0
            ? (double?)null
            : successful.Average(x => x.ImpliedVolatility),

        AverageAbsolutePricingError = successful.Count == 0
            ? (double?)null
            : successful.Average(x => x.AbsolutePricingError),

        MaximumAbsolutePricingError = successful.Count == 0
            ? (double?)null
            : successful.Max(x => x.AbsolutePricingError),

        AverageIterations = successful.Count == 0
            ? 0.0
            : successful.Average(x => x.Iterations),

        AverageFunctionEvaluations = successful.Count == 0
            ? 0.0
            : successful.Average(x => x.FunctionEvaluations),

        StatusSummary = results
            .GroupBy(x => x.Status.ToString())
            .ToDictionary(x => x.Key, x => x.Count()),

        DurationMilliseconds = stopwatch.Elapsed.TotalMilliseconds,

        SuccessfulSample = successful.Take(limit),
        FailedSample = failed.Take(limit)
    });
});

app.MapPost("/api/implied-volatility/{collectionId}",
    async (
        string collectionId,
        string? ticker,
        ImpliedVolatilityCalculationService service,
        CancellationToken cancellationToken) =>
{
    var settings = new MarketDataPreprocessingSettings
    {
        QuoteFilterSettings = QuoteFilterPresets.Standard
    };

    var stopwatch =
        System.Diagnostics.Stopwatch.StartNew();

    var results = await service.CalculateAsync(
        collectionId,
        ticker,
        settings,
        cancellationToken,
        persist: true);

    stopwatch.Stop();

    return Results.Ok(new
    {
        CollectionId = collectionId,
        Ticker = ticker,
        Preset = "standard",

        PersistedCount = results.Count,

        SuccessfulCount = results.Count(
            x => x.IsConverged),

        FailedCount = results.Count(
            x => !x.IsConverged),

        DurationMilliseconds =
            stopwatch.Elapsed.TotalMilliseconds
    });
});

app.MapGet("/api/volatility-curve/{collectionId}/{ticker}",
    async (
        string collectionId,
        string ticker,
        BlackVarianceCurveService service,
        CancellationToken cancellationToken) =>
{
    try
    {
        var result = await service.BuildAsync(
            collectionId,
            ticker,
            cancellationToken);

        return Results.Ok(result);
    }
    catch (InvalidOperationException exception)
    {
        return Results.BadRequest(new
        {
            Error = exception.Message
        });
    }
});

app.MapGet("/api/volatility-surface/{collectionId}/{ticker}",
    async (
        string collectionId,
        string ticker,
        BlackVarianceSurfaceService service,
        CancellationToken cancellationToken) =>
{
    try
    {
        var result = await service.BuildAsync(
            collectionId,
            ticker,
            cancellationToken);

        return Results.Ok(result);
    }
    catch (InvalidOperationException exception)
    {
        return Results.BadRequest(new
        {
            Error = exception.Message
        });
    }
});


app.MapGet(
    "/api/implied-volatility-observations/{collectionId}/{ticker}",
    async (
        string collectionId,
        string ticker,
        ImpliedVolatilityObservationService service,
        CancellationToken cancellationToken) =>
{
    var result = await service.GetAsync(
        collectionId,
        ticker,
        cancellationToken);

    if (result is null)
    {
        return Results.NotFound(new
        {
            Error = "No converged implied volatility observations found.",
            CollectionId = collectionId,
            Ticker = ticker.Trim().ToUpperInvariant()
        });
    }

    return Results.Ok(result);
});

app.Run();

public partial class Program { }
