namespace Inventory.Api.Models.Products;

public sealed record UpdateProductRequest(
    decimal? Price,
    int? QuantityInStock,
    TranslationRequest?[]? Translations,
    int[]? CategoryIds);
