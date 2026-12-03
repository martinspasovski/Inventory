using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Inventory.Domain.Products;
using Inventory.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Inventory.Api.Tests;

public sealed class MutateProductTests
{
    [SqlServerFact]
    public Task Update_ReplacesCollectionsAndKeepsSku_ThenRejectsOldTag() =>
        SqlServerTest.WithDatabaseAsync(async factory =>
        {
            await using var scope = factory.Services.CreateAsyncScope();
            var database = scope.ServiceProvider.GetRequiredService<InventoryDbContext>();
            await database.Database.MigrateAsync();
            using var client = factory.CreateClient();
            var location = await CreateAsync(client);
            var initialTag = await ReadTagAsync(client, location);
            var originalEnglish = await database.Set<ProductTranslation>().AsNoTracking()
                .SingleAsync(translation => translation.LanguageCode == "en");
            database.ProductImages.Add(new ProductImage(originalEnglish.ProductId, "cover.jpg", "image/jpeg"));
            await database.SaveChangesAsync();

            using var update = await MutateAsync(client, HttpMethod.Put, location, initialTag, new
            {
                sku = "SHOULD-NOT-CHANGE",
                price = 10,
                quantityInStock = 2,
                categoryIds = Array.Empty<int>(),
                translations = new[] { new { languageCode = "en", name = "Updated drill" } }
            });
            Assert.Equal(HttpStatusCode.NoContent, update.StatusCode);

            using var current = await client.GetAsync(location);
            Assert.Equal(HttpStatusCode.OK, current.StatusCode);
            Assert.NotEqual(initialTag, current.Headers.ETag?.ToString());
            using var body = JsonDocument.Parse(await current.Content.ReadAsStringAsync());
            Assert.Equal("DRILL", body.RootElement.GetProperty("sku").GetString());
            Assert.Equal(0, body.RootElement.GetProperty("categories").GetArrayLength());
            Assert.Equal(1, body.RootElement.GetProperty("gallery").GetArrayLength());
            var translation = Assert.Single(body.RootElement.GetProperty("translations").EnumerateArray());
            Assert.Equal("Updated drill", translation.GetProperty("name").GetString());
            var persistedEnglish = await database.Set<ProductTranslation>().AsNoTracking().SingleAsync();
            Assert.Equal(originalEnglish.Id, persistedEnglish.Id);
            Assert.Equal(originalEnglish.CreatedOn, persistedEnglish.CreatedOn);
            Assert.True(persistedEnglish.ModifiedOn > originalEnglish.ModifiedOn);

            using var stale = await MutateAsync(client, HttpMethod.Put, location, initialTag, Replacement([1]));
            Assert.Equal(HttpStatusCode.PreconditionFailed, stale.StatusCode);
        });

    [SqlServerFact]
    public Task Update_MissingTagInvalidReplacementAndNoOp_DoNotChangeVersion() =>
        SqlServerTest.WithDatabaseAsync(async factory =>
        {
            await using var scope = factory.Services.CreateAsyncScope();
            var database = scope.ServiceProvider.GetRequiredService<InventoryDbContext>();
            await database.Database.MigrateAsync();
            using var client = factory.CreateClient();
            var location = await CreateAsync(client);
            var tag = await ReadTagAsync(client, location);

            using var missing = await MutateAsync(client, HttpMethod.Put, location, null, Replacement([1]));
            using var missingDelete = await MutateAsync(client, HttpMethod.Delete, location, null);
            using var invalidTag = await MutateAsync(client, HttpMethod.Delete, location, "not-quoted");
            using var wildcard = await MutateAsync(client, HttpMethod.Delete, location, "*");
            using var weak = await MutateAsync(client, HttpMethod.Delete, location, $"W/{tag}");
            using var invalid = await MutateAsync(client, HttpMethod.Put, location, tag, Replacement([999]));
            using var incomplete = await MutateAsync(client, HttpMethod.Put, location, tag, new
            {
                price = 10,
                quantityInStock = 2,
                translations = new[] { new { languageCode = "en", name = "Drill" } }
            });
            using var noOp = await MutateAsync(client, HttpMethod.Put, location, $"\"stale\", {tag}", Replacement([1]));

            Assert.Equal((HttpStatusCode)428, missing.StatusCode);
            Assert.Equal((HttpStatusCode)428, missingDelete.StatusCode);
            Assert.Equal(HttpStatusCode.BadRequest, invalidTag.StatusCode);
            Assert.Equal(HttpStatusCode.BadRequest, wildcard.StatusCode);
            Assert.Equal(HttpStatusCode.PreconditionFailed, weak.StatusCode);
            Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
            Assert.Equal(HttpStatusCode.BadRequest, incomplete.StatusCode);
            Assert.Equal(HttpStatusCode.NoContent, noOp.StatusCode);
            Assert.Equal(tag, await ReadTagAsync(client, location));
        });

    [SqlServerFact]
    public Task Update_ConcurrentRelatedWrites_AllowOnlyOneSave() =>
        SqlServerTest.WithDatabaseAsync(async factory =>
        {
            await using var scope = factory.Services.CreateAsyncScope();
            var database = scope.ServiceProvider.GetRequiredService<InventoryDbContext>();
            await database.Database.MigrateAsync();
            using var client = factory.CreateClient();
            var location = await CreateAsync(client);
            var tag = await ReadTagAsync(client, location);

            var first = MutateAsync(client, HttpMethod.Put, location, tag, Replacement([1, 2], "First drill"));
            var second = MutateAsync(client, HttpMethod.Put, location, tag, Replacement([1, 2], "Second drill"));
            await Task.WhenAll(first, second);
            using var firstResponse = await first;
            using var secondResponse = await second;
            var responses = new[] { firstResponse, secondResponse };
            Assert.Single(responses, response => response.StatusCode == HttpStatusCode.NoContent);
            Assert.Single(responses, response => response.StatusCode == HttpStatusCode.PreconditionFailed);
            Assert.NotEqual(tag, await ReadTagAsync(client, location));
        });

    [SqlServerFact]
    public Task Delete_RemovesOwnedRowsAndReleasesSku_WhenGalleryDoesNotChangeTag() =>
        SqlServerTest.WithDatabaseAsync(async factory =>
        {
            await using var scope = factory.Services.CreateAsyncScope();
            var database = scope.ServiceProvider.GetRequiredService<InventoryDbContext>();
            await database.Database.MigrateAsync();
            using var client = factory.CreateClient();
            var location = await CreateAsync(client);
            var productId = await database.Products.Select(product => product.Id).SingleAsync();
            var initialTag = await ReadTagAsync(client, location);
            using var update = await MutateAsync(client, HttpMethod.Put, location, initialTag, Replacement([2]));
            Assert.Equal(HttpStatusCode.NoContent, update.StatusCode);
            var tag = await ReadTagAsync(client, location);
            Assert.NotEqual(initialTag, tag);
            using var stale = await MutateAsync(client, HttpMethod.Delete, location, initialTag);
            Assert.Equal(HttpStatusCode.PreconditionFailed, stale.StatusCode);

            database.ProductImages.Add(new ProductImage(productId, "cover.jpg", "image/jpeg"));
            await database.SaveChangesAsync();
            using var deleted = await MutateAsync(client, HttpMethod.Delete, location, tag);
            using var lookup = await client.GetAsync(location);
            using var repeatedDelete = await MutateAsync(client, HttpMethod.Delete, location, tag);

            Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, lookup.StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, repeatedDelete.StatusCode);
            Assert.Empty(await database.Set<ProductTranslation>().ToArrayAsync());
            Assert.Empty(await database.Set<ProductCategory>().ToArrayAsync());
            Assert.Empty(await database.ProductImages.ToArrayAsync());
            Assert.Equal(2, await database.Categories.CountAsync());
            Assert.NotEqual(location, await CreateAsync(client));
        });

    private static object Replacement(int[] categoryIds, string englishName = "Drill") => new
    {
        price = 10,
        quantityInStock = 2,
        categoryIds,
        translations = new[]
        {
            new { languageCode = "en", name = englishName },
            new { languageCode = "fr", name = "Perceuse" }
        }
    };

    private static async Task<string> CreateAsync(HttpClient client)
    {
        using var response = await client.PostAsJsonAsync("/products", new
        {
            sku = "drill",
            price = 10,
            quantityInStock = 2,
            categoryIds = new[] { 1 },
            translations = new[]
            {
                new { languageCode = "en", name = "Drill" },
                new { languageCode = "fr", name = "Perceuse" }
            }
        });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return Assert.IsType<Uri>(response.Headers.Location).ToString();
    }

    private static async Task<string> ReadTagAsync(HttpClient client, string location)
    {
        using var response = await client.GetAsync(location);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(response.Headers.ETag);
        return response.Headers.ETag.ToString();
    }

    private static async Task<HttpResponseMessage> MutateAsync(
        HttpClient client, HttpMethod method, string location, string? tag, object? body = null)
    {
        using var request = new HttpRequestMessage(method, location);
        if (tag is not null)
        {
            request.Headers.TryAddWithoutValidation("If-Match", tag);
        }

        if (body is not null)
        {
            request.Content = JsonContent.Create(body);
        }

        return await client.SendAsync(request);
    }
}
