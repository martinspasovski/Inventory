using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace Inventory.Api.Tests;

public sealed class ApiStartupTests
{
    [Theory]
    [InlineData("Development", HttpStatusCode.OK)]
    [InlineData("Production", HttpStatusCode.NotFound)]
    public async Task ApiDocumentation_IsAvailableOnlyInDevelopment(string environment, HttpStatusCode expected)
    {
        await using var factory = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder => builder.UseEnvironment(environment));
        using var client = factory.CreateClient();

        using var documentResponse = await client.GetAsync("/openapi/v1.json");
        using var uiResponse = await client.GetAsync("/swagger/index.html");

        Assert.Equal(expected, documentResponse.StatusCode);
        Assert.Equal(expected, uiResponse.StatusCode);

        if (expected == HttpStatusCode.OK)
        {
            using var document = JsonDocument.Parse(await documentResponse.Content.ReadAsStringAsync());
            Assert.True(document.RootElement.GetProperty("paths").TryGetProperty("/health/database", out _));
            Assert.Contains("/openapi/v1.json", await uiResponse.Content.ReadAsStringAsync());
        }
    }

    [Fact]
    public async Task DatabaseHealth_WithoutConnectionString_ReturnsServiceUnavailable()
    {
        await using var factory = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder => builder.UseSetting("ConnectionStrings:Inventory", ""));
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/health/database");

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }
}
