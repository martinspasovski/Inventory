using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Xunit;

namespace Inventory.Api.Tests;

public sealed class SqlServerStartupTests
{
    private const string TestConnectionSetting = "INVENTORY_TEST_SQL_CONNECTION";

    [SqlServerFact]
    public async Task DatabaseHealth_WithIsolatedSqlServerDatabase_ReturnsAvailable()
    {
        var settings = new SqlConnectionStringBuilder(Environment.GetEnvironmentVariable(TestConnectionSetting))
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
                .WithWebHostBuilder(builder => builder.ConfigureAppConfiguration((_, config) =>
                    config.AddInMemoryCollection(new Dictionary<string, string?>
                    {
                        ["ConnectionStrings:Inventory"] = settings.ConnectionString
                    })));
            using var client = factory.CreateClient();

            using var response = await client.GetAsync("/health/database");

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.True((await response.Content.ReadFromJsonAsync<DatabaseHealthResponse>())?.DatabaseAvailable);
        }
        finally
        {
            await using var drop = new SqlCommand($"DROP DATABASE [{databaseName}]", admin);
            await drop.ExecuteNonQueryAsync();
        }
    }

    private sealed record DatabaseHealthResponse(bool DatabaseAvailable);

    private sealed class SqlServerFactAttribute : FactAttribute
    {
        public SqlServerFactAttribute()
        {
            if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(TestConnectionSetting)))
            {
                Skip = $"Set {TestConnectionSetting} to run the SQL Server integration test.";
            }
        }
    }
}
