using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.EventLog;
using Xunit;

namespace Inventory.Api.Tests;

internal static class SqlServerTest
{
    public const string ConnectionSetting = "INVENTORY_TEST_SQL_CONNECTION";

    public static async Task WithDatabaseAsync(Func<WebApplicationFactory<Program>, Task> test)
    {
        var settings = new SqlConnectionStringBuilder(Environment.GetEnvironmentVariable(ConnectionSetting))
        {
            InitialCatalog = "master",
            Pooling = false
        };
        var databaseName = $"InventoryTests_{Guid.NewGuid():N}";

        await using var admin = new SqlConnection(settings.ConnectionString);
        await admin.OpenAsync();
        await using var create = new SqlCommand($"CREATE DATABASE [{databaseName}]", admin);
        await create.ExecuteNonQueryAsync();

        try
        {
            settings.InitialCatalog = databaseName;
            await using var factory = new WebApplicationFactory<Program>()
                .WithWebHostBuilder(builder => builder
                    .ConfigureAppConfiguration((_, config) =>
                        config.AddInMemoryCollection(new Dictionary<string, string?>
                        {
                            ["ConnectionStrings:Inventory"] = settings.ConnectionString
                        }))
                    .ConfigureLogging(logging =>
                    {
                        if (OperatingSystem.IsWindows())
                        {
                            logging.AddFilter<EventLogLoggerProvider>(_ => false);
                        }
                    }));
            await test(factory);
        }
        finally
        {
            await using var drop = new SqlCommand($"DROP DATABASE [{databaseName}]", admin);
            await drop.ExecuteNonQueryAsync();
        }
    }
}

internal sealed class SqlServerFactAttribute : FactAttribute
{
    public SqlServerFactAttribute()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(SqlServerTest.ConnectionSetting)))
        {
            Skip = $"Set {SqlServerTest.ConnectionSetting} to run the SQL Server integration test.";
        }
    }
}
