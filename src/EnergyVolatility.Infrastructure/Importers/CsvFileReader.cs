using System.Globalization;
using CsvHelper;
using CsvHelper.Configuration;
using EnergyVolatility.Domain.Models;

namespace EnergyVolatility.Infrastructure.Importers;

public static class CsvFileReader
{
    public static async Task<List<T>> ReadAsync<T>(
        string filePath,
        ImportResult result,
        Func<T, List<string>> validator,
        CancellationToken cancellationToken = default)
        where T : class
    {
        if (!File.Exists(filePath))
            throw new FileNotFoundException(
                "CSV file not found.", filePath);

        var configuration = new CsvConfiguration(
            CultureInfo.InvariantCulture)
        {
            HasHeaderRecord = true,
            IgnoreBlankLines = true,
            TrimOptions = TrimOptions.Trim
        };

        using var reader = new StreamReader(filePath);
        using var csv = new CsvReader(reader, configuration);

        var records = new List<T>();

        if (!await csv.ReadAsync())
            throw new InvalidDataException("CSV file is empty.");

        csv.ReadHeader();
        csv.ValidateHeader<T>();

        while (await csv.ReadAsync())
        {
            cancellationToken.ThrowIfCancellationRequested();

            result.TotalRecords++;

            try
            {
                var record = csv.GetRecord<T>();
                var errors = validator(record);

                if (errors.Count > 0)
                {
                    result.RejectedRecords++;

                    result.Errors.Add(
                        $"Row {csv.Parser.Row}: " +
                        string.Join("; ", errors));

                    continue;
                }

                records.Add(record);
            }
            catch (CsvHelperException ex)
            {
                result.RejectedRecords++;

                result.Errors.Add(
                    $"Row {csv.Parser.Row}: {ex.Message}");
            }
        }

        return records;
    }
}