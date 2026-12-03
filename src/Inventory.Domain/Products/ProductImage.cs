namespace Inventory.Domain.Products;

public sealed class ProductImage(int productId, string storageKey, string contentType) : IAuditedEntity
{
    public int Id { get; private set; }
    public int ProductId { get; private set; } = productId;
    public string StorageKey { get; private set; } = storageKey;
    public string ContentType { get; private set; } = contentType;
    public DateTimeOffset CreatedOn { get; private set; }
    public DateTimeOffset ModifiedOn { get; private set; }
}
