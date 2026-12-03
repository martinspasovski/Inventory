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
            var paths = document.RootElement.GetProperty("paths");
            Assert.True(paths.TryGetProperty("/health/database", out _));
            var product = paths.GetProperty("/products/{id}");
            Assert.True(product.GetProperty("get").GetProperty("responses").GetProperty("200")
                .GetProperty("headers").TryGetProperty("ETag", out _));
            foreach (var method in new[] { "put", "delete" })
            {
                Assert.Contains(product.GetProperty(method).GetProperty("parameters").EnumerateArray(),
                    parameter => parameter.GetProperty("name").GetString() == "If-Match"
                        && parameter.GetProperty("in").GetString() == "header"
                        && parameter.GetProperty("required").GetBoolean());
            }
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
