namespace Inventory.Application.Products.List.Models;

public sealed record ProductListPage(IReadOnlyList<ProductListItem> Items, int Page, int PageSize, int TotalCount);

public sealed record ProductListItem(
    int Id,
    string Name,
    string Sku,
    IReadOnlyList<ProductListCategory> Categories,
    decimal Price,
    int QuantityInStock,
    int? CoverImageId);

public sealed record ProductListCategory(int Id, string Name);
