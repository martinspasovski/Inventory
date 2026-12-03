using Inventory.Application.Products.Write.Models;

namespace Inventory.Application.Products.Create.Models;

public sealed record CreateProductCommand(
    string? Sku,
    decimal? Price,
    int? QuantityInStock,
    TranslationInput?[]? Translations,
    int[]? CategoryIds) : IProductWriteInput;
