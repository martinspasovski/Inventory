using Inventory.Api.Models.Products;
using Inventory.Application.Products.Create.Models;
using Inventory.Application.Products.Details.Models;
using Riok.Mapperly.Abstractions;

namespace Inventory.Api.Mappings;

[Mapper]
internal static partial class ProductMapping
{
    public static partial CreateProductCommand ToCommand(CreateProductRequest request);
    public static partial CreatedProductResponse ToResponse(CreatedProduct product);

    [MapperIgnoreTarget(nameof(ProductDetailsResponse.CoverImageUrl))]
    [MapNestedProperties(nameof(ResolvedProductDetails.Product))]
    public static partial ProductDetailsResponse ToDetailsResponse(ResolvedProductDetails result);

    private static GalleryImageResponse ToGalleryImage(ProductImageDetails image) =>
        new(image.Id, $"/products/{image.ProductId}/images/{image.Id}");
}
