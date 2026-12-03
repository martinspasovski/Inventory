namespace Inventory.Api.Models.Products;

public sealed record ProductListRequest(string? Search, int? CategoryId, string? Language, int? Page, int? PageSize);
