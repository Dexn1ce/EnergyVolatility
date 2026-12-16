using System.Text.RegularExpressions;
using EnergyVolatility.Domain.Entities;
using EnergyVolatility.Domain.Interfaces;
using EnergyVolatility.Domain.Models;
using EnergyVolatility.Infrastructure.CsvModels;
using EnergyVolatility.Infrastructure.Data;
using EnergyVolatility.Infrastructure.Validation;
using Microsoft.EntityFrameworkCore;

namespace EnergyVolatility.Infrastructure.Importers;

public sealed class OptionsDataImporter : IOptionsDataImporter
{
    private readonly VolatilityDbContext _db;

    public OptionsDataImporter(VolatilityDbContext db)
    {
        _db = db;
    }

    public async Task<ImportResult> ImportAsync(
        string filePath,
        CancellationToken cancellationToken = default)
    {
        var result = new ImportResult
        {
            SourceFile = filePath
        };

        string collectionId = ExtractCollectionId(filePath);

        var records =
            await CsvFileReader.ReadAsync<OptionCsvRecord>(
                filePath,
                result,
                OptionRecordValidator.Validate,
                cancellationToken);

        await using var transaction =
            await _db.Database.BeginTransactionAsync(
                cancellationToken);

        var underlyings = await _db.Underlyings
            .ToDictionaryAsync(
                x => x.Symbol,
                cancellationToken);

        var contracts = await _db.OptionContracts
            .Include(x => x.Underlying)
            .ToDictionaryAsync(
                x => x.ContractSymbol,
                cancellationToken);

        var snapshots = await _db.MarketSnapshots
            .Include(x => x.Underlying)
            .ToDictionaryAsync(
                x => x.Id,
                cancellationToken);

        var snapshotIds = records
            .Select(x => x.SnapshotId)
            .Distinct()
            .ToArray();

        var existingQuotes = await _db.OptionQuotes
            .Include(x => x.OptionContract)
            .Where(x => snapshotIds.Contains(
                x.MarketSnapshotId))
            .ToListAsync(cancellationToken);

        var quotes = existingQuotes.ToDictionary(
            x => (
                x.OptionContract.ContractSymbol,
                x.MarketSnapshotId));

        foreach (var record in records)
        {
            cancellationToken.ThrowIfCancellationRequested();

            string symbol =
                record.UnderlyingSymbol.ToUpperInvariant();

            string optionType =
                record.OptionType.Equals(
                    "Call",
                    StringComparison.OrdinalIgnoreCase)
                    ? "Call"
                    : "Put";

            // Check consistency of existing contracts.

            if (contracts.TryGetValue(
                    record.ContractSymbol,
                    out var knownContract) &&
                (knownContract.Underlying.Symbol != symbol ||
                 knownContract.StrikePrice != record.StrikePrice ||
                 knownContract.ExpirationDate != record.ExpirationDate ||
                 knownContract.OptionType != optionType))
            {
                Reject(result, record,
                    "Conflicting option contract metadata.");

                continue;
            }

            // Check consistency of existing snapshots.

            if (snapshots.TryGetValue(
                    record.SnapshotId,
                    out var knownSnapshot) &&
                (knownSnapshot.Underlying.Symbol != symbol ||
                 knownSnapshot.CollectionId != collectionId ||
                 knownSnapshot.UnderlyingPrice != record.SpotPrice ||
                 knownSnapshot.ObservationTimestamp !=
                    record.CapturedAt.UtcDateTime ||
                 knownSnapshot.SpotQuoteTimestamp !=
                    record.SpotQuoteTime?.UtcDateTime))
            {
                Reject(result, record,
                    "Conflicting market snapshot metadata.");

                continue;
            }

            // Create the underlying if necessary.

            if (!underlyings.TryGetValue(
                    symbol, out var underlying))
            {
                underlying = new Underlying
                {
                    Symbol = symbol
                };

                _db.Underlyings.Add(underlying);

                underlyings.Add(symbol, underlying);
            }

            // Create the option contract if necessary.

            if (!contracts.TryGetValue(
                    record.ContractSymbol, out var contract))
            {
                contract = new OptionContract
                {
                    Underlying = underlying,
                    ContractSymbol = record.ContractSymbol,
                    StrikePrice = record.StrikePrice,
                    ExpirationDate = record.ExpirationDate,
                    OptionType = optionType
                };

                _db.OptionContracts.Add(contract);

                contracts.Add(
                    record.ContractSymbol, contract);
            }

            // Create the market snapshot if necessary.

            if (!snapshots.TryGetValue(
                    record.SnapshotId, out var snapshot))
            {
                snapshot = new MarketSnapshot
                {
                    Id = record.SnapshotId,
                    Underlying = underlying,
                    CollectionId = collectionId,
                    ObservationTimestamp =
                        record.CapturedAt.UtcDateTime,
                    UnderlyingPrice = record.SpotPrice,
                    SpotQuoteTimestamp =
                        record.SpotQuoteTime?.UtcDateTime
                };

                _db.MarketSnapshots.Add(snapshot);

                snapshots.Add(record.SnapshotId, snapshot);
            }

            var quoteKey = (
                record.ContractSymbol,
                record.SnapshotId);

            // Convert validated decimal counts to integers.

            long? volume = record.Volume.HasValue
                ? (long)record.Volume.Value
                : null;

            long? openInterest = record.OpenInterest.HasValue
                ? (long)record.OpenInterest.Value
                : null;

            // Handle existing quotes.

            if (quotes.TryGetValue(
                    quoteKey, out var existingQuote))
            {
                bool unchanged =
                    existingQuote.BidPrice == record.BidPrice &&
                    existingQuote.AskPrice == record.AskPrice &&
                    existingQuote.LastPrice == record.LastPrice &&
                    existingQuote.Volume == volume &&
                    existingQuote.OpenInterest == openInterest &&
                    existingQuote.MarketImpliedVolatility ==
                        record.MarketImpliedVolatility &&
                    existingQuote.LastTradeTimestamp ==
                        record.LastTradeDate?.UtcDateTime;

                if (unchanged)
                {
                    result.SkippedRecords++;
                    continue;
                }

                Reject(result, record,
                    "Conflicting quote for an existing snapshot.");

                continue;
            }

            // Create a new option quote.

            var quote = new OptionQuote
            {
                OptionContract = contract,
                MarketSnapshot = snapshot,
                BidPrice = record.BidPrice,
                AskPrice = record.AskPrice,
                LastPrice = record.LastPrice,
                Volume = volume,
                OpenInterest = openInterest,
                MarketImpliedVolatility =
                    record.MarketImpliedVolatility,
                LastTradeTimestamp =
                    record.LastTradeDate?.UtcDateTime
            };

            _db.OptionQuotes.Add(quote);

            quotes.Add(quoteKey, quote);

            result.InsertedRecords++;
        }

        await _db.SaveChangesAsync(cancellationToken);

        await transaction.CommitAsync(cancellationToken);

        result.Complete();

        return result;
    }

    private static string ExtractCollectionId(string filePath)
    {
        string fileName = Path.GetFileNameWithoutExtension(
            filePath);

        var match = Regex.Match(
            fileName,
            @"\d{8}T\d{6}Z$");

        if (!match.Success)
        {
            throw new InvalidDataException(
                $"Cannot determine collection ID from {fileName}.");
        }

        return match.Value;
    }

    private static void Reject(
        ImportResult result,
        OptionCsvRecord record,
        string reason)
    {
        result.RejectedRecords++;

        result.Errors.Add(
            $"{record.ContractSymbol}, " +
            $"{record.SnapshotId}: {reason}");
    }
}
