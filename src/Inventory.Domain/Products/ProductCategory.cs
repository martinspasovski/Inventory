namespace Inventory.Domain.Products;

public sealed class ProductCategory(int categoryId) : IAuditedEntity
{
    public int Id { get; private set; }
    public int ProductId { get; private set; }
    public int CategoryId { get; private set; } = categoryId;
    public DateTimeOffset CreatedOn { get; private set; }
    public DateTimeOffset ModifiedOn { get; private set; }
}
