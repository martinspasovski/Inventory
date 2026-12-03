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

    public bool ReplaceEditableDetails(
        decimal price,
        int quantityInStock,
        IEnumerable<ProductTranslation> translations,
        IEnumerable<int> categoryIds)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(price);
        ArgumentOutOfRangeException.ThrowIfNegative(quantityInStock);

        var changed = Price != price || QuantityInStock != quantityInStock;
        Price = price;
        QuantityInStock = quantityInStock;
        changed |= ReplaceTranslations(translations);
        changed |= ReplaceCategories(categoryIds);
        return changed;
    }

    private bool ReplaceTranslations(IEnumerable<ProductTranslation> translations)
    {
        var pending = translations.ToDictionary(translation => translation.LanguageCode, StringComparer.Ordinal);
        var changed = _translations.RemoveAll(translation => !pending.ContainsKey(translation.LanguageCode)) > 0;

        foreach (var translation in _translations)
        {
            var replacement = pending[translation.LanguageCode];
            changed |= translation.ReplaceText(replacement.Name, replacement.Description);
            pending.Remove(translation.LanguageCode);
        }

        _translations.AddRange(pending.Values);
        return changed || pending.Count > 0;
    }

    private bool ReplaceCategories(IEnumerable<int> categoryIds)
    {
        var pending = categoryIds.ToHashSet();
        var removed = _categories.RemoveAll(assignment => !pending.Contains(assignment.CategoryId));
        pending.ExceptWith(_categories.Select(assignment => assignment.CategoryId));
        _categories.AddRange(pending.Select(id => new ProductCategory(id)));
        return removed > 0 || pending.Count > 0;
    }
}
