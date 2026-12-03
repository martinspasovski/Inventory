using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Inventory.Domain.Categories;
using Inventory.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Inventory.Api.Tests;

public sealed class CategoryManagementTests
{
    private const string CategoriesPath = "/categories";

    [SqlServerFact]
    public Task Create_TrimsNameAndPublishesCategoryWithoutSavingProduct()
    {
        return SqlServerTest.WithDatabaseAsync(async factory =>
        {
            await using var scope = factory.Services.CreateAsyncScope();
            var database = scope.ServiceProvider.GetRequiredService<InventoryDbContext>();
            await database.Database.MigrateAsync();
            using var client = factory.CreateClient();

            using var invalid = await client.PostAsJsonAsync(CategoriesPath, new { name = "   " });
            Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
            await AssertNameErrorAsync(invalid);

            var longestAllowedName = new string('A', Category.NameMaxLength);
            using var tooLong = await client.PostAsJsonAsync(CategoriesPath, new { name = longestAllowedName + "A" });
            Assert.Equal(HttpStatusCode.BadRequest, tooLong.StatusCode);
            await AssertNameErrorAsync(tooLong);
            using var atLimit = await client.PostAsJsonAsync(CategoriesPath, new { name = $" {longestAllowedName} " });
            Assert.Equal(HttpStatusCode.Created, atLimit.StatusCode);
            var longestCategory = Assert.IsType<CategoryRow>(await atLimit.Content.ReadFromJsonAsync<CategoryRow>());
            Assert.Equal(longestAllowedName, longestCategory.Name);

            using var created = await client.PostAsJsonAsync(CategoriesPath, new { name = "  Drills  " });
            Assert.Equal(HttpStatusCode.Created, created.StatusCode);
            var category = Assert.IsType<CategoryRow>(await created.Content.ReadFromJsonAsync<CategoryRow>());
            Assert.True(category.Id > 0);
            Assert.Equal("Drills", category.Name);

            var catalog = Assert.IsType<CategoryRow[]>(await client.GetFromJsonAsync<CategoryRow[]>(CategoriesPath));
            Assert.Contains(category, catalog);
            Assert.Empty(await database.Products.ToListAsync());
        });
    }

    [SqlServerFact]
    public Task Names_RejectConcurrentDuplicatesAndConflictingRename()
    {
        return SqlServerTest.WithDatabaseAsync(async factory =>
        {
            await using var scope = factory.Services.CreateAsyncScope();
            var database = scope.ServiceProvider.GetRequiredService<InventoryDbContext>();
            await database.Database.MigrateAsync();
            using var client = factory.CreateClient();

            var posts = new[]
            {
                client.PostAsJsonAsync(CategoriesPath, new { name = " Power Tools " }),
                client.PostAsJsonAsync(CategoriesPath, new { name = "power tools" })
            };
            var responses = await Task.WhenAll(posts);
            using var first = responses[0];
            using var second = responses[1];
            var created = Assert.Single(responses, response => response.StatusCode == HttpStatusCode.Created);
            await AssertNameErrorAsync(Assert.Single(responses, response => response.StatusCode == HttpStatusCode.Conflict));
            var category = Assert.IsType<CategoryRow>(await created.Content.ReadFromJsonAsync<CategoryRow>());

            using var conflict = await client.PutAsJsonAsync($"{CategoriesPath}/{category.Id}", new { name = " tools " });
            Assert.Equal(HttpStatusCode.Conflict, conflict.StatusCode);
            await AssertNameErrorAsync(conflict);
            var catalog = Assert.IsType<CategoryRow[]>(await client.GetFromJsonAsync<CategoryRow[]>(CategoriesPath));
            Assert.Contains(category, catalog);
        });
    }

    [SqlServerFact]
    public Task Rename_CaseOnlyChangePreservesProductAssignments()
    {
        return SqlServerTest.WithDatabaseAsync(async factory =>
        {
            await using var scope = factory.Services.CreateAsyncScope();
            var database = scope.ServiceProvider.GetRequiredService<InventoryDbContext>();
            await database.Database.MigrateAsync();
            using var client = factory.CreateClient();
            var toolsId = await database.Categories.Where(category => category.Name == "Tools")
                .Select(category => category.Id).SingleAsync();
            using var createdProduct = await client.PostAsJsonAsync("/products", new
            {
                sku = "drill",
                price = 25,
                quantityInStock = 1,
                categoryIds = new[] { toolsId },
                translations = new[] { new { languageCode = "en", name = "Drill" } }
            });
            Assert.Equal(HttpStatusCode.Created, createdProduct.StatusCode);
            var location = Assert.IsType<Uri>(createdProduct.Headers.Location);

            using var renamed = await client.PutAsJsonAsync($"{CategoriesPath}/{toolsId}", new { name = " TOOLS " });
            using var missing = await client.PutAsJsonAsync($"{CategoriesPath}/{int.MaxValue}", new { name = "Missing" });
            using var product = await client.GetAsync(location);
            Assert.Equal(HttpStatusCode.NoContent, renamed.StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
            Assert.Equal(HttpStatusCode.OK, product.StatusCode);
            using var body = JsonDocument.Parse(await product.Content.ReadAsStringAsync());
            var assignment = Assert.Single(body.RootElement.GetProperty("categories").EnumerateArray());
            Assert.Equal(toolsId, assignment.GetProperty("id").GetInt32());
            Assert.Equal("TOOLS", assignment.GetProperty("name").GetString());
        });
    }

    private static async Task AssertNameErrorAsync(HttpResponseMessage response)
    {
        using var problem = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.True(problem.RootElement.GetProperty("errors").TryGetProperty("name", out _));
    }

    private sealed record CategoryRow(int Id, string Name);
}
