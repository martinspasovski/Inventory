using System.Net.Mime;
using Inventory.Application.Products.Images.Models;
using Inventory.Domain.Products;
using Microsoft.Extensions.Options;

namespace Inventory.Application.Products.Images;

public sealed class ProductGallery(
    IProductImageRepository repository,
    IProductImageStorage storage,
    IOptions<ProductImageOptions> options)
{
    public async Task<UploadedProductImage> UploadAsync(
        int productId, Stream? content, long length, string? mediaType, CancellationToken cancellationToken)
    {
        if (content is null || length <= 0)
        {
            throw new ProductImageException(ProductImageFailure.InvalidUpload, "Supply one nonempty image.");
        }

        if (length > options.Value.MaximumFileBytes)
        {
            throw new ProductImageException(ProductImageFailure.FileTooLarge,
                $"The image must be {options.Value.MaximumFileMebibytes} MiB or smaller.");
        }

        var contentType = string.IsNullOrWhiteSpace(mediaType) || mediaType.Length > ProductImage.ContentTypeMaxLength
            ? MediaTypeNames.Application.Octet
            : mediaType;

        var image = new ProductImage(productId, Guid.NewGuid().ToString("N"), contentType);
        await storage.WriteAsync(image.StorageKey, content, cancellationToken);
        ImageAddResult result;
        try
        {
            result = await repository.TryAddAsync(image, cancellationToken);
        }
        catch
        {
            var committed = await repository.ResolveFailedUploadAsync(image.StorageKey);
            if (committed is not null)
            {
                return new UploadedProductImage(committed.Id, committed.ProductId);
            }

            throw;
        }

        if (result == ImageAddResult.Added)
        {
            return new UploadedProductImage(image.Id, image.ProductId);
        }

        storage.Delete(image.StorageKey);
        if (result == ImageAddResult.ProductNotFound)
        {
            throw new ProductImageException(ProductImageFailure.ProductNotFound, "Product not found.");
        }

        throw new ProductImageException(ProductImageFailure.GalleryFull,
            $"The gallery can contain at most {options.Value.MaximumImages} images.");
    }

    public async Task<StoredProductImage> ReadAsync(int productId, int imageId, CancellationToken cancellationToken)
    {
        var image = await repository.FindAsync(productId, imageId, cancellationToken);
        var content = image is null ? null : storage.OpenRead(image.StorageKey);
        if (image is null || content is null)
        {
            throw new ProductImageException(ProductImageFailure.ImageNotFound, "Product image not found.");
        }

        return new StoredProductImage(content, image.ContentType);
    }

    public async Task DeleteAsync(int productId, int imageId, CancellationToken cancellationToken)
    {
        var storageKey = await repository.DeleteAsync(productId, imageId, cancellationToken);
        if (storageKey is null)
        {
            throw new ProductImageException(ProductImageFailure.ImageNotFound, "Product image not found.");
        }

        storage.Delete(storageKey);
    }
}
