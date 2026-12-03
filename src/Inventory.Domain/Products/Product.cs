namespace Inventory.Domain.Products;

public sealed class Product : IAuditedEntity
{
    private readonly List<ProductTranslation> _translations = [];
    private readonly List<ProductCategory> _categories = [];

    private Product()
    {
    }

    public Product(
        string sku,
        decimal price,
        int quantityInStock,
        IEnumerable<ProductTranslation> translations,
        IEnumerable<int> categoryIds)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(price);
        ArgumentOutOfRangeException.ThrowIfNegative(quantityInStock);

        Sku = sku.Trim().ToUpperInvariant();
        Price = price;
        QuantityInStock = quantityInStock;
        _translations.AddRange(translations);
        _categories.AddRange(categoryIds.Distinct().Select(id => new ProductCategory(id)));
    }

    public int Id { get; private set; }
    public byte[] Version { get; private set; } = [];
    public string Sku { get; private set; } = null!;
    public decimal Price { get; private set; }
    public int QuantityInStock { get; private set; }
    public IReadOnlyCollection<ProductTranslation> Translations => _translations;
    public IReadOnlyCollection<ProductCategory> Categories => _categories;
    public DateTimeOffset CreatedOn { get; private set; }
    public DateTimeOffset ModifiedOn { get; private set; }
}
