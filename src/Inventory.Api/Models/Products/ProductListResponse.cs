using Inventory.Api.Models.Categories;

namespace Inventory.Api.Models.Products;

public sealed record ProductListResponse(IReadOnlyList<ProductListItemResponse> Items, int Page, int PageSize, int TotalCount);

public sealed record ProductListItemResponse(
    int Id,
    string Name,
    string Sku,
    IReadOnlyList<CategoryResponse> Categories,
    decimal Price,
    int QuantityInStock,
    string? CoverImageUrl);
