namespace Inventory.Application.Products.List.Models;

public sealed record ProductListQuery(string? Search, int? CategoryId, string? Language, int? Page, int? PageSize);

public sealed record ProductListCriteria(string? Search, int? CategoryId, string Language, int Page, int PageSize)
{
    public string FallbackLanguage => ProductLanguages.English;
}
