namespace Inventory.Domain.Categories;

public sealed class Category(string name) : IAuditedEntity
{
    public int Id { get; private set; }
    public string Name { get; private set; } = name;
    public DateTimeOffset CreatedOn { get; private set; }
    public DateTimeOffset ModifiedOn { get; private set; }
}
