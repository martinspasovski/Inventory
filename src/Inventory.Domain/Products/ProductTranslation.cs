namespace Inventory.Domain.Products;

public sealed class ProductTranslation(string languageCode, string name, string? description) : IAuditedEntity
{
    public int Id { get; private set; }
    public int ProductId { get; private set; }
    public string LanguageCode { get; private set; } = languageCode;
    public string Name { get; private set; } = name;
    public string? Description { get; private set; } = description;
    public DateTimeOffset CreatedOn { get; private set; }
    public DateTimeOffset ModifiedOn { get; private set; }

    internal bool ReplaceText(string name, string? description)
    {
        var changed = Name != name || Description != description;
        Name = name;
        Description = description;
        return changed;
    }
}
