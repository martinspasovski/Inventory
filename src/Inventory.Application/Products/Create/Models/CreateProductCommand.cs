namespace Inventory.Application.Products.Create.Models;

public sealed record CreateProductCommand(
    string? Sku,
    decimal? Price,
    int? QuantityInStock,
    TranslationInput?[]? Translations,
    int[]? CategoryIds);

public sealed record TranslationInput(string? LanguageCode, string? Name, string? Description);
