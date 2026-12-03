using Inventory.Api.Models.Products;
using Inventory.Application.Products.Create.Models;
using Riok.Mapperly.Abstractions;

namespace Inventory.Api.Mappings;

[Mapper]
internal static partial class ProductMapping
{
    public static partial CreateProductCommand ToCommand(CreateProductRequest request);
    public static partial CreatedProductResponse ToResponse(CreatedProduct product);
}
