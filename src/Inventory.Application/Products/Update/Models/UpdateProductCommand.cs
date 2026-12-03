using Inventory.Application.Products.Write.Models;

namespace Inventory.Application.Products.Update.Models;

public sealed record UpdateProductCommand(
    decimal? Price,
    int? QuantityInStock,
    TranslationInput?[]? Translations,
    int[]? CategoryIds) : IProductWriteInput;
