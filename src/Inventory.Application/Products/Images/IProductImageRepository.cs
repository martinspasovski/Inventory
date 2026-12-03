using Inventory.Domain.Products;

namespace Inventory.Application.Products.Images;

public interface IProductImageRepository
{
    Task<ImageAddResult> TryAddAsync(ProductImage image, CancellationToken cancellationToken);
    Task<ProductImage?> FindAsync(int productId, int imageId, CancellationToken cancellationToken);
    Task<string?> DeleteAsync(int productId, int imageId, CancellationToken cancellationToken);
    Task<ProductImage?> ResolveFailedUploadAsync(string storageKey);
}

public enum ImageAddResult
{
    Added,
    ProductNotFound,
    GalleryFull
}
