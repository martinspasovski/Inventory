using Inventory.Api.Models.Categories;

namespace Inventory.Api.Models.Products;

public sealed record CreatedProductResponse(
    int Id,
    string Sku,
    decimal Price,
    int QuantityInStock,
    IReadOnlyList<TranslationResponse> Translations,
    IReadOnlyList<CategoryResponse> Categories);

public sealed record TranslationResponse(string LanguageCode, string Name, string? Description);
