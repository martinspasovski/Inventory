namespace Inventory.Api.Models.Products;

public sealed record CreateProductRequest(
    string? Sku,
    decimal? Price,
    int? QuantityInStock,
    TranslationRequest?[]? Translations,
    int[]? CategoryIds);

public sealed record TranslationRequest(string? LanguageCode, string? Name, string? Description);
