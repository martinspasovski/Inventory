using Inventory.Api.Models.Categories;

namespace Inventory.Api.Models.Products;

public sealed record ProductDetailsResponse(
    int Id,
    string Sku,
    decimal Price,
    int QuantityInStock,
    string ResolvedLanguageCode,
    IReadOnlyList<TranslationResponse> Translations,
    IReadOnlyList<CategoryResponse> Categories,
    IReadOnlyList<GalleryImageResponse> Gallery)
{
    public string? CoverImageUrl => Gallery.Count == 0 ? null : Gallery[0].Url;
}

public sealed record GalleryImageResponse(int Id, string Url);
