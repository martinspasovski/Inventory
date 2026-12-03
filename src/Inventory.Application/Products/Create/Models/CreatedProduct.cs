namespace Inventory.Application.Products.Create.Models;

public sealed record CreatedProduct(
    int Id,
    string Sku,
    decimal Price,
    int QuantityInStock,
    IReadOnlyList<CreatedTranslation> Translations,
    IReadOnlyList<AssignedCategory> Categories);

public sealed record CreatedTranslation(string LanguageCode, string Name, string? Description);

public sealed record AssignedCategory(int Id, string Name);
