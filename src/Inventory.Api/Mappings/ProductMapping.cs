using Inventory.Api.Models.Products;
using Inventory.Application.Products.Create.Models;
using Inventory.Application.Products.Details.Models;
using Inventory.Application.Products.List.Models;
using Inventory.Application.Products.Update.Models;
using Riok.Mapperly.Abstractions;

namespace Inventory.Api.Mappings;

[Mapper]
internal static partial class ProductMapping
{
    public static partial CreateProductCommand ToCommand(CreateProductRequest request);
    public static partial UpdateProductCommand ToCommand(UpdateProductRequest request);
    public static partial CreatedProductResponse ToResponse(CreatedProduct product);

    [MapperIgnoreTarget(nameof(ProductDetailsResponse.CoverImageUrl))]
    [MapNestedProperties(nameof(ResolvedProductDetails.Product))]
    public static partial ProductDetailsResponse ToDetailsResponse(ResolvedProductDetails result);

    public static partial ProductListQuery ToQuery(ProductListRequest request);
    public static partial ProductListResponse ToListResponse(ProductListPage page);

    [MapperIgnoreSource(nameof(ProductListItem.CoverImageId))]
    [MapPropertyFromSource(nameof(ProductListItemResponse.CoverImageUrl), Use = nameof(ToCoverImageUrl))]
    private static partial ProductListItemResponse ToListItem(ProductListItem item);

    private static string? ToCoverImageUrl(ProductListItem item) =>
        item.CoverImageId is int imageId ? GetImageUrl(item.Id, imageId) : null;

    private static GalleryImageResponse ToGalleryImage(ProductImageDetails image) =>
        new(image.Id, GetImageUrl(image.ProductId, image.Id));

    private static string GetImageUrl(int productId, int imageId) => $"/products/{productId}/images/{imageId}";
}
