using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Inventory.Application.Products.Images;
using Inventory.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Inventory.Api.Tests;

public sealed class ProductGalleryTests
{
    private const string PngContentType = "image/png";
    private const string FileField = "file";
    private static readonly byte[] Png = Convert.FromBase64String(
        "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAIAAACQd1PeAAAADElEQVR4nGP4z8AAAAMBAQDJ/pLvAAAAAElFTkSuQmCC");

    [SqlServerFact]
    public Task Upload_ServesStoredBytesAndKeepsEditTag_WhenCoverIsDeleted()
    {
        return WithGalleryAsync(async (client, _, directory) =>
        {
            var product = await CreateProductAsync(client, "drill");
            var other = await CreateProductAsync(client, "saw");
            var originalTag = await ReadTagAsync(client, product);
            var first = await UploadPngAsync(client, product);
            var second = await UploadPngAsync(client, product);

            using var image = await client.GetAsync(first.Url);
            Assert.Equal(HttpStatusCode.OK, image.StatusCode);
            Assert.Equal(PngContentType, image.Content.Headers.ContentType?.MediaType);
            Assert.Equal(Png, await image.Content.ReadAsByteArrayAsync());
            using var wrongOwner = await client.GetAsync($"{other}/images/{first.Id}");
            Assert.Equal(HttpStatusCode.NotFound, wrongOwner.StatusCode);
            Assert.Equal(first.Url, await ReadCoverAsync(client, product));

            using var deletion = await client.DeleteAsync(first.Url);
            Assert.Equal(HttpStatusCode.NoContent, deletion.StatusCode);
            using var missing = await client.GetAsync(first.Url);
            Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
            Assert.Equal(second.Url, await ReadCoverAsync(client, product));
            Assert.Equal(originalTag, await ReadTagAsync(client, product));
            Assert.Single(directory.GetFiles());
        });
    }

    [SqlServerFact]
    public Task Upload_EnforcesConfiguredLimits()
    {
        var limits = new ProductImageOptions { MaximumImages = 2, MaximumFileMebibytes = 1 };
        return WithGalleryAsync(async (client, database, _) =>
        {
            var product = await CreateProductAsync(client, "drill");
            var route = $"{product}/images";

            using var noImage = new MultipartFormDataContent();
            using var missing = await client.PostAsync(route, noImage);
            Assert.Equal(HttpStatusCode.BadRequest, missing.StatusCode);
            using var twoImages = Multipart(Png, PngContentType);
            twoImages.Add(new ByteArrayContent(Png), "extra", "extra.png");
            using var multiple = await client.PostAsync(route, twoImages);
            Assert.Equal(HttpStatusCode.BadRequest, multiple.StatusCode);
            using var oversizedImage = Multipart(new byte[limits.MaximumFileBytes + 1], PngContentType);
            using var oversized = await client.PostAsync(route, oversizedImage);
            Assert.Equal(HttpStatusCode.RequestEntityTooLarge, oversized.StatusCode);
            using var oversizedRequest = Multipart(new byte[limits.MaximumRequestBytes + 1], PngContentType);
            using var rejectedRequest = await client.PostAsync(route, oversizedRequest);
            Assert.Equal(HttpStatusCode.RequestEntityTooLarge, rejectedRequest.StatusCode);
            Assert.Empty(await database.ProductImages.ToListAsync());

            for (var index = 0; index < limits.MaximumImages; index++)
            {
                await UploadPngAsync(client, product);
            }

            using var extraImage = Multipart(Png, PngContentType);
            using var fullGallery = await client.PostAsync(route, extraImage);
            Assert.Equal(HttpStatusCode.Conflict, fullGallery.StatusCode);
            Assert.Equal(limits.MaximumImages, await database.ProductImages.CountAsync());
        }, limits);
    }

    [SqlServerFact]
    public Task Upload_StoresBytesAsReceivedWithTheSuppliedMediaType()
    {
        return WithGalleryAsync(async (client, _, _) =>
        {
            var product = await CreateProductAsync(client, "drill");
            foreach (var mediaType in new[] { "image/gif", "application/octet-stream" })
            {
                using var form = Multipart(Png, mediaType);
                using var response = await client.PostAsync($"{product}/images", form);
                Assert.Equal(HttpStatusCode.Created, response.StatusCode);
                var saved = Assert.IsType<ImageResponse>(await response.Content.ReadFromJsonAsync<ImageResponse>());
                using var download = await client.GetAsync(saved.Url);
                Assert.Equal(HttpStatusCode.OK, download.StatusCode);
                Assert.Equal(mediaType, download.Content.Headers.ContentType?.MediaType);
                Assert.Equal(Png, await download.Content.ReadAsByteArrayAsync());
            }
        });
    }

    [SqlServerFact]
    public Task DeleteProduct_RemovesImageRowsAndFiles_EvenIfOneFileIsAlreadyMissing()
    {
        return WithGalleryAsync(async (client, database, directory) =>
        {
            var product = await CreateProductAsync(client, "drill");
            var image = await UploadPngAsync(client, product);
            await UploadPngAsync(client, product);
            var first = await database.ProductImages.AsNoTracking().SingleAsync(item => item.Id == image.Id);
            File.Delete(Path.Combine(directory.FullName, first.StorageKey));
            Assert.Single(directory.GetFiles());

            using var request = new HttpRequestMessage(HttpMethod.Delete, product);
            request.Headers.TryAddWithoutValidation("If-Match", await ReadTagAsync(client, product));
            using var deleted = await client.SendAsync(request);
            Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);
            using var missing = await client.GetAsync(image.Url);
            Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
            Assert.Empty(await database.ProductImages.ToListAsync());
            Assert.Empty(directory.GetFiles());
        });
    }

    private static Task WithGalleryAsync(
        Func<HttpClient, InventoryDbContext, DirectoryInfo, Task> test, ProductImageOptions? limits = null)
    {
        return SqlServerTest.WithDatabaseAsync(async factory =>
        {
            var directory = Directory.CreateTempSubdirectory("InventoryGalleryTests_");
            try
            {
                var section = ProductImageOptions.SectionName;
                var settings = new Dictionary<string, string?>
                {
                    [$"{section}:{nameof(ProductImageOptions.Path)}"] = directory.FullName
                };
                if (limits is not null)
                {
                    settings[$"{section}:{nameof(ProductImageOptions.MaximumImages)}"] =
                        limits.MaximumImages.ToString(CultureInfo.InvariantCulture);
                    settings[$"{section}:{nameof(ProductImageOptions.MaximumFileMebibytes)}"] =
                        limits.MaximumFileMebibytes.ToString(CultureInfo.InvariantCulture);
                }

                await using var application = factory.WithWebHostBuilder(builder => builder.ConfigureAppConfiguration(
                    (_, configuration) => configuration.AddInMemoryCollection(settings)));
                await using var scope = application.Services.CreateAsyncScope();
                var database = scope.ServiceProvider.GetRequiredService<InventoryDbContext>();
                await database.Database.MigrateAsync();
                using var client = application.CreateClient();
                await test(client, database, directory);
            }
            finally
            {
                var relative = Path.GetRelativePath(Path.GetTempPath(), directory.FullName);
                Assert.Equal(directory.Name, relative);
                Assert.StartsWith("InventoryGalleryTests_", relative);
                directory.Delete(recursive: true);
            }
        });
    }

    private static async Task<string> CreateProductAsync(HttpClient client, string sku)
    {
        using var response = await client.PostAsJsonAsync("/products", new
        {
            sku,
            price = 25,
            quantityInStock = 1,
            translations = new[] { new { languageCode = "en", name = sku } }
        });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return Assert.IsType<Uri>(response.Headers.Location).ToString();
    }

    private static async Task<ImageResponse> UploadPngAsync(HttpClient client, string product)
    {
        using var content = Multipart(Png, PngContentType);
        using var response = await client.PostAsync($"{product}/images", content);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var image = Assert.IsType<ImageResponse>(await response.Content.ReadFromJsonAsync<ImageResponse>());
        Assert.Equal(image.Url, response.Headers.Location?.ToString());
        return image;
    }

    private static MultipartFormDataContent Multipart(byte[] bytes, string mediaType)
    {
        var content = new MultipartFormDataContent();
        var file = new ByteArrayContent(bytes);
        file.Headers.ContentType = new MediaTypeHeaderValue(mediaType);
        content.Add(file, FileField, "upload.bin");
        return content;
    }

    private static async Task<string?> ReadCoverAsync(HttpClient client, string product)
    {
        using var response = await client.GetAsync(product);
        response.EnsureSuccessStatusCode();
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return body.RootElement.GetProperty("coverImageUrl").GetString();
    }

    private static async Task<string?> ReadTagAsync(HttpClient client, string product)
    {
        using var response = await client.GetAsync(product);
        response.EnsureSuccessStatusCode();
        return response.Headers.ETag?.ToString();
    }

    private sealed record ImageResponse(int Id, string Url);
}
