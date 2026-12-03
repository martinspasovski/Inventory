using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Inventory.Infrastructure.Persistence;
using Inventory.Domain.Products;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.EventLog;
using Xunit;

namespace Inventory.Api.Tests;

public sealed class ListProductsTests
{
    [SqlServerFact]
    public async Task List_DefaultsAndPagesStableResults_WithCategoriesAndCover()
    {
        await SqlServerTest.WithDatabaseAsync(async factory =>
        {
            await using var scope = factory.Services.CreateAsyncScope();
            var database = scope.ServiceProvider.GetRequiredService<InventoryDbContext>();
            await database.Database.MigrateAsync();

            var first = Product("TIE-1", "Anchor", [1, 2]);
            var second = Product("TIE-2", "Anchor", [1]);
            database.Products.AddRange(Enumerable.Range(1, 19)
                .Select(index => Product($"PART-{index}", "Washer", [])));
            await database.SaveChangesAsync();
            database.Products.Add(first);
            await database.SaveChangesAsync();
            database.Products.Add(second);
            await database.SaveChangesAsync();
            var cover = new ProductImage(first.Id, "cover.jpg", "image/jpeg");
            database.ProductImages.Add(cover);
            await database.SaveChangesAsync();
            database.ProductImages.Add(new ProductImage(first.Id, "additional.jpg", "image/jpeg"));
            await database.SaveChangesAsync();

            using var client = factory.CreateClient();
            var defaults = await GetPage(client, "/products?search=%20%20");
            Assert.Equal((1, 20, 21), (defaults.Page, defaults.PageSize, defaults.TotalCount));
            Assert.Equal(20, defaults.Items.Length);
            Assert.Equal(new[] { first.Id, second.Id }, defaults.Items.Take(2).Select(item => item.Id));
            var firstItem = defaults.Items[0];
            Assert.Equal("Anchor", firstItem.Name);
            Assert.Equal("TIE-1", firstItem.Sku);
            Assert.Equal(2.50m, firstItem.Price);
            Assert.Equal(4, firstItem.QuantityInStock);
            Assert.Equal(new[] { "Tools", "Safety Equipment" }, firstItem.Categories.Select(category => category.Name));
            Assert.Equal($"/products/{first.Id}/images/{cover.Id}", firstItem.CoverImageUrl);
            Assert.Null(defaults.Items[1].CoverImageUrl);

            var secondPage = await GetPage(client, "/products?page=2");
            Assert.Equal(21, secondPage.TotalCount);
            Assert.DoesNotContain(Assert.Single(secondPage.Items).Id, defaults.Items.Select(item => item.Id));
            var beyond = await GetPage(client, "/products?page=2147483647&pageSize=100");
            Assert.Empty(beyond.Items);
            Assert.Equal(21, beyond.TotalCount);
        });
    }

    [SqlServerFact]
    public async Task List_SearchesResolvedNameOrSkuLiterallyAndCombinesCategoryFilter()
    {
        await SqlServerTest.WithDatabaseAsync(async factory =>
        {
            await using var scope = factory.Services.CreateAsyncScope();
            var database = scope.ServiceProvider.GetRequiredService<InventoryDbContext>();
            await database.Database.MigrateAsync();
            var translated = Product("TOOLS_1", "Hidden drill", [1], ("mk", "Завртка"));
            var fallback = Product("FALLBACK", "Drill [50%]", [1, 2]);
            var otherCategory = Product("DRILL-18V", "Spare part", [2], ("mk", "Алат"));
            var resemblingWildcard = Product("TOOLSX1", "Drill X50Y", [1]);
            var translatedLater = Product("CLAMP", "A fixture", [1], ("mk", "Стегач"));
            database.Products.AddRange(translated, fallback, otherCategory, resemblingWildcard, translatedLater);
            await database.SaveChangesAsync();

            using var client = factory.CreateClient();
            var fallbackSearch = await GetPage(client, "/products?language=MK&search=%20dRiLl%20&categoryId=1");
            Assert.Equal(2, fallbackSearch.TotalCount);
            Assert.Contains(fallbackSearch.Items, item => item.Id == fallback.Id);
            Assert.Contains(fallbackSearch.Items, item => item.Id == resemblingWildcard.Id);
            var localized = await GetPage(client, "/products?language=mk&search=" + Uri.EscapeDataString("ЗАВРТ"));
            Assert.Equal("Завртка", Assert.Single(localized.Items).Name);
            var localizedOrder = await GetPage(client, "/products?language=mk&categoryId=1");
            Assert.Equal(new[] { translated.Id, translatedLater.Id }, localizedOrder.Items
                .Where(item => item.Id == translated.Id || item.Id == translatedLater.Id).Select(item => item.Id));
            var sku = await GetPage(client, "/products?language=mk&search=drill&categoryId=2");
            Assert.Contains(sku.Items, item => item.Sku == "DRILL-18V");
            Assert.Equal(2, sku.TotalCount);
            var literalName = await GetPage(client, "/products?search=%5B50%25%5D");
            Assert.Equal(fallback.Id, Assert.Single(literalName.Items).Id);
            var literalSku = await GetPage(client, "/products?search=tools_1");
            Assert.Equal(translated.Id, Assert.Single(literalSku.Items).Id);
            var absentCategory = await GetPage(client, "/products?categoryId=999");
            Assert.Empty(absentCategory.Items);
            Assert.Equal(0, absentCategory.TotalCount);
        });
    }

    [Theory]
    [InlineData("page=0", "page")]
    [InlineData("pageSize=0", "pageSize")]
    [InlineData("pageSize=101", "pageSize")]
    [InlineData("language=de", "language")]
    public async Task List_RejectsInvalidQueryParameters(string query, string field)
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
        using var response = await client.GetAsync("/products?" + query);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        using var problem = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.True(problem.RootElement.GetProperty("errors").TryGetProperty(field, out _));
    }

    private static Product Product(string sku, string englishName, int[] categories, params (string Code, string Name)[] translations) =>
        new(sku, 2.50m, 4, new[] { new ProductTranslation("en", englishName, null) }
            .Concat(translations.Select(translation => new ProductTranslation(translation.Code, translation.Name, null))), categories);

    private static async Task<PageResponse> GetPage(HttpClient client, string request)
    {
        using var response = await client.GetAsync(request);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return Assert.IsType<PageResponse>(await response.Content.ReadFromJsonAsync<PageResponse>());
    }

    private sealed record PageResponse(ProductRow[] Items, int Page, int PageSize, int TotalCount);
    private sealed record ProductRow(int Id, string Name, string Sku, CategoryRow[] Categories, decimal Price, int QuantityInStock, string? CoverImageUrl);
    private sealed record CategoryRow(int Id, string Name);
}
