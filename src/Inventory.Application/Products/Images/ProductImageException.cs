namespace Inventory.Application.Products.Images;

public sealed class ProductImageException(ProductImageFailure failure, string message) : Exception(message)
{
    public ProductImageFailure Failure { get; } = failure;
}

public enum ProductImageFailure
{
    ProductNotFound,
    ImageNotFound,
    InvalidUpload,
    FileTooLarge,
    GalleryFull
}
