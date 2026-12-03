using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Inventory.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.EventLog;
using Xunit;

namespace Inventory.Api.Tests;

public sealed class CreateProductTests
{
    [Theory]
    [InlineData("""{"sku":"drill","quantityInStock":0,"translations":[{"languageCode":"en","name":"Drill"}]}""", "price")]
    [InlineData("""{"sku":"drill","price":0,"quantityInStock":1.5,"translations":[{"languageCode":"en","name":"Drill"}]}""", "quantityInStock")]
    [InlineData("""{"sku":"drill","price":-1,"quantityInStock":0,"translations":[{"languageCode":"en","name":"Drill"}]}""", "price")]
    [InlineData("""{"sku":"drill","price":0.001,"quantityInStock":0,"translations":[{"languageCode":"en","name":"Drill"}]}""", "price")]
    [InlineData("""{"sku":"drill","price":0,"quantityInStock":-1,"translations":[{"languageCode":"en","name":"Drill"}]}""", "quantityInStock")]
    [InlineData("""{"sku":"drill","price":0,"quantityInStock":0,"translations":[{"languageCode":"mk","name":"Дупчалка"}]}""", "translations")]
    [InlineData("""{"sku":"drill","price":0,"quantityInStock":0,"translations":[{"languageCode":"en","name":" " }]}""", "translations[0].name")]
    [InlineData("""{"sku":"drill","price":0,"quantityInStock":0,"translations":[{"languageCode":"en","name":"Drill"},{"languageCode":" EN ","name":"Drill"}]}""", "translations")]
    [InlineData("""{"sku":"drill","price":0,"quantityInStock":0,"translations":[{"languageCode":"en","name":"Drill"},{"languageCode":"de","name":"Drill"}]}""", "translations[1].languageCode")]
    [InlineData("""{"sku":"drill","price":0,"quantityInStock":0,"translations":[null,{"languageCode":"en","name":"Drill"}]}""", "translations[0]")]
    public async Task Create_WithInvalidInput_ReturnsFieldError(string body, string field)
    {
        await using var factory = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder => builder.ConfigureLogging(logging =>
            {
                if (OperatingSystem.IsWindows())
                {
                    logging.AddFilter<EventLogLoggerProvider>(_ => false);
                }
            }));
        using var client = factory.CreateClient();
        using var response = await client.PostAsync("/products", new StringContent(body, System.Text.Encoding.UTF8, "application/json"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        using var problem = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Contains(problem.RootElement.GetProperty("errors").EnumerateObject(),
            error => error.Name.TrimStart('$', '.').Equals(field, StringComparison.OrdinalIgnoreCase));
    }

    [SqlServerFact]
    public async Task Create_ValidProduct_ReturnsCreatedAndPersistsOwnedRows()
    {
        await SqlServerTest.WithDatabaseAsync(async factory =>
        {
            await using var scope = factory.Services.CreateAsyncScope();
            var database = scope.ServiceProvider.GetRequiredService<InventoryDbContext>();
            await database.Database.MigrateAsync();
            using var client = factory.CreateClient();
            using var response = await client.PostAsJsonAsync("/products", new
            {
                sku = " drill-18v ",
                price = 0,
                quantityInStock = 0,
                categoryIds = new[] { 1, 2 },
                translations = new[]
                {
                    new { languageCode = "en", name = "Drill" },
                    new { languageCode = "mk", name = "Дупчалка" },
                    new { languageCode = "fr", name = "Perceuse" }
                }
            });

            Assert.Equal(HttpStatusCode.Created, response.StatusCode);
            using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            var id = body.RootElement.GetProperty("id").GetInt32();
            Assert.True(id > 0);
            Assert.Equal($"/products/{id}", response.Headers.Location?.ToString());
            Assert.Equal("DRILL-18V", body.RootElement.GetProperty("sku").GetString());
            Assert.Equal(2, body.RootElement.GetProperty("categories").GetArrayLength());

            var product = await database.Products.Include(item => item.Translations)
                .Include(item => item.Categories).SingleAsync();
            Assert.Equal(id, product.Id);
            Assert.Equal(0, product.Price);
            Assert.Equal(0, product.QuantityInStock);
            Assert.Equal(3, product.Translations.Count);
            Assert.Equal(new[] { 1, 2 }, product.Categories.Select(category => category.CategoryId).Order());
            Assert.True(product.CreatedOn > DateTimeOffset.UnixEpoch);
            Assert.Equal(product.CreatedOn, product.ModifiedOn);
            Assert.All(product.Translations, translation => Assert.Equal(product.CreatedOn, translation.CreatedOn));
            Assert.All(product.Categories, category => Assert.Equal(product.CreatedOn, category.CreatedOn));
        });
    }

    [SqlServerFact]
    public async Task Create_UnknownCategoryAndConcurrentDuplicate_LeavesOnlyOneProduct()
    {
        await SqlServerTest.WithDatabaseAsync(async factory =>
        {
            await using var scope = factory.Services.CreateAsyncScope();
            var database = scope.ServiceProvider.GetRequiredService<InventoryDbContext>();
            await database.Database.MigrateAsync();
            using var client = factory.CreateClient();
            static object Request(string sku, int[] categories) => new
            {
                sku,
                price = 10,
                quantityInStock = 1,
                categoryIds = categories,
                translations = new[] { new { languageCode = "en", name = "Drill" } }
            };

            using var invalid = await client.PostAsJsonAsync("/products", Request("drill", [999]));
            Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
            Assert.Empty(await database.Products.ToListAsync());

            var first = client.PostAsJsonAsync("/products", Request(" drill ", []));
            var second = client.PostAsJsonAsync("/products", Request("DRILL", []));
            await Task.WhenAll(first, second);
            using var firstResponse = await first;
            using var secondResponse = await second;
            var responses = new[] { firstResponse, secondResponse };
            Assert.Single(responses, response => response.StatusCode == HttpStatusCode.Created);
            var duplicate = Assert.Single(responses, response => response.StatusCode == HttpStatusCode.Conflict);
            using var problem = JsonDocument.Parse(await duplicate.Content.ReadAsStringAsync());
            Assert.True(problem.RootElement.GetProperty("errors").TryGetProperty("sku", out _));
            Assert.Equal(1, await database.Products.CountAsync());
        });
    }
}
