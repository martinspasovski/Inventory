namespace Inventory.Api.Http;

internal static class ProductImageUrls
{
    private const string ProductsSegment = "products";
    private const string ImagesSegment = "images";
    public const string GalleryRoute = ProductsSegment + "/{id:int}/" + ImagesSegment;

    public static string ForImage(int productId, int imageId)
    {
        return $"/{ProductsSegment}/{productId}/{ImagesSegment}/{imageId}";
    }
}
