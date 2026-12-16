using Npgsql;
using Xunit;

namespace EnergyVolatility.IntegrationTests;

public class DatabaseConnectivityTests
{
    [Fact]
    public async Task PostgreSql_ShouldBeAccessible()
    {
        string connectionString =
            Environment.GetEnvironmentVariable(
                "TEST_DB_CONNECTION_STRING"
            )
            ?? throw new InvalidOperationException(
                "Test connection string is missing."
            );

        await using var connection =
            new NpgsqlConnection(connectionString);

        await connection.OpenAsync();

        await using var command =
            new NpgsqlCommand("SELECT 1;", connection);

        var result =
            await command.ExecuteScalarAsync();

        Assert.Equal(1, Convert.ToInt32(result));
    }
}