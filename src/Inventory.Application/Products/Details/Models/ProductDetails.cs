namespace Inventory.Application.Products.Details.Models;

public sealed record ProductDetails(
    int Id,
    string Sku,
    decimal Price,
    int QuantityInStock,
    byte[] Version,
    IReadOnlyList<ProductTranslationDetails> Translations,
    IReadOnlyList<ProductCategoryDetails> Categories,
    IReadOnlyList<ProductImageDetails> Gallery);

public sealed record ProductTranslationDetails(string LanguageCode, string Name, string? Description);

public sealed record ProductCategoryDetails(int Id, string Name);

public sealed record ProductImageDetails(int Id, int ProductId);

public sealed record ResolvedProductDetails(ProductDetails Product, string ResolvedLanguageCode);
