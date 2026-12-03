using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Inventory.Domain.Products;
using Inventory.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Inventory.Api.Tests;

public sealed class ReadProductTests
{
    [SqlServerFact]
    public async Task Get_UsesProductLocationAndResolvesWholeTranslations()
    {
        await SqlServerTest.WithDatabaseAsync(async factory =>
        {
            await using var scope = factory.Services.CreateAsyncScope();
            var database = scope.ServiceProvider.GetRequiredService<InventoryDbContext>();
            await database.Database.MigrateAsync();
            using var client = factory.CreateClient();
            using var created = await client.PostAsJsonAsync("/products", new
            {
                sku = "drill",
                price = 49.95m,
                quantityInStock = 3,
                categoryIds = new[] { 1 },
                translations = new[]
                {
                    new { languageCode = "en", name = "Drill", description = (string?)"Includes battery." },
                    new { languageCode = "mk", name = "Дупчалка", description = (string?)null }
                }
            });
            Assert.Equal(HttpStatusCode.Created, created.StatusCode);
            var location = Assert.IsType<Uri>(created.Headers.Location);

            using var defaultResponse = await client.GetAsync(location);
            using var frenchResponse = await client.GetAsync($"{location}?language=fr");
            using var macedonianResponse = await client.GetAsync($"{location}?language=MK");
            using var unknownResponse = await client.GetAsync("/products/2147483647");
            using var invalidLanguage = await client.GetAsync($"{location}?language=de");

            Assert.Equal(HttpStatusCode.OK, defaultResponse.StatusCode);
            Assert.Equal(HttpStatusCode.OK, frenchResponse.StatusCode);
            Assert.Equal(HttpStatusCode.OK, macedonianResponse.StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, unknownResponse.StatusCode);
            Assert.Equal(HttpStatusCode.BadRequest, invalidLanguage.StatusCode);
            using var english = JsonDocument.Parse(await defaultResponse.Content.ReadAsStringAsync());
            using var french = JsonDocument.Parse(await frenchResponse.Content.ReadAsStringAsync());
            using var macedonian = JsonDocument.Parse(await macedonianResponse.Content.ReadAsStringAsync());
            Assert.Equal("en", english.RootElement.GetProperty("resolvedLanguageCode").GetString());
            Assert.Equal("en", french.RootElement.GetProperty("resolvedLanguageCode").GetString());
            var details = macedonian.RootElement;
            Assert.Equal("mk", details.GetProperty("resolvedLanguageCode").GetString());
            Assert.Equal("DRILL", details.GetProperty("sku").GetString());
            Assert.Equal(49.95m, details.GetProperty("price").GetDecimal());
            Assert.Equal(3, details.GetProperty("quantityInStock").GetInt32());
            Assert.Equal(1, details.GetProperty("categories")[0].GetProperty("id").GetInt32());
            Assert.Equal("Tools", details.GetProperty("categories")[0].GetProperty("name").GetString());
            Assert.Equal(2, details.GetProperty("translations").GetArrayLength());
            var translated = details.GetProperty("translations").EnumerateArray()
                .Single(row => row.GetProperty("languageCode").GetString() == "mk");
            Assert.Equal("Дупчалка", translated.GetProperty("name").GetString());
            Assert.Equal(JsonValueKind.Null, translated.GetProperty("description").ValueKind);
            Assert.Equal(0, details.GetProperty("gallery").GetArrayLength());
            Assert.Equal(JsonValueKind.Null, details.GetProperty("coverImageUrl").ValueKind);
            Assert.NotNull(defaultResponse.Headers.ETag);
            Assert.True(defaultResponse.Headers.CacheControl?.NoStore);
            Assert.False(defaultResponse.Headers.ETag.IsWeak);
            Assert.Equal(defaultResponse.Headers.ETag, macedonianResponse.Headers.ETag);
        });
    }

    [SqlServerFact]
    public async Task Get_OrdersGalleryAndKeepsEditTagIndependentOfImages()
    {
        await SqlServerTest.WithDatabaseAsync(async factory =>
        {
            await using var scope = factory.Services.CreateAsyncScope();
            var database = scope.ServiceProvider.GetRequiredService<InventoryDbContext>();
            await database.Database.MigrateAsync();
            using var client = factory.CreateClient();
            using var created = await client.PostAsJsonAsync("/products", new
            {
                sku = "camera",
                price = 35,
                quantityInStock = 1,
                translations = new[] { new { languageCode = "en", name = "Camera" } }
            });
            Assert.Equal(HttpStatusCode.Created, created.StatusCode);
            var location = Assert.IsType<Uri>(created.Headers.Location);
            using var createdBody = JsonDocument.Parse(await created.Content.ReadAsStringAsync());
            var id = createdBody.RootElement.GetProperty("id").GetInt32();
            using var before = await client.GetAsync(location);
            Assert.Equal(HttpStatusCode.OK, before.StatusCode);
            Assert.NotNull(before.Headers.ETag);

            var first = new ProductImage(id, "one.jpg", "image/jpeg");
            var second = new ProductImage(id, "two.png", "image/png");
            database.ProductImages.Add(first);
            await database.SaveChangesAsync();
            database.ProductImages.Add(second);
            await database.SaveChangesAsync();

            using var withGallery = await client.GetAsync(location);
            Assert.Equal(HttpStatusCode.OK, withGallery.StatusCode);
            Assert.Equal(before.Headers.ETag, withGallery.Headers.ETag);
            using var body = JsonDocument.Parse(await withGallery.Content.ReadAsStringAsync());
            var gallery = body.RootElement.GetProperty("gallery");
            Assert.Equal(new[] { first.Id, second.Id }, gallery.EnumerateArray().Select(image => image.GetProperty("id").GetInt32()));
            Assert.Equal($"/products/{id}/images/{first.Id}", gallery[0].GetProperty("url").GetString());
            Assert.Equal($"/products/{id}/images/{second.Id}", gallery[1].GetProperty("url").GetString());
            Assert.Equal(gallery[0].GetProperty("url").GetString(), body.RootElement.GetProperty("coverImageUrl").GetString());

            await database.Products.Where(product => product.Id == id)
                .ExecuteUpdateAsync(update => update.SetProperty(product => product.QuantityInStock, 2));
            using var afterEdit = await client.GetAsync(location);
            Assert.Equal(HttpStatusCode.OK, afterEdit.StatusCode);
            Assert.NotNull(afterEdit.Headers.ETag);
            Assert.NotEqual(withGallery.Headers.ETag, afterEdit.Headers.ETag);
        });
    }
}
