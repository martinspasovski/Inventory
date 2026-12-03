using System.Net;
using System.Net.Http.Json;
using Xunit;

namespace Inventory.Api.Tests;

public sealed class SqlServerStartupTests
{
    [SqlServerFact]
    public async Task DatabaseHealth_WithIsolatedSqlServerDatabase_ReturnsAvailable()
    {
        await SqlServerTest.WithDatabaseAsync(async factory =>
        {
            using var client = factory.CreateClient();

            using var response = await client.GetAsync("/health/database");

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.True((await response.Content.ReadFromJsonAsync<DatabaseHealthResponse>())?.DatabaseAvailable);
        });
    }

    private sealed record DatabaseHealthResponse(bool DatabaseAvailable);
}
