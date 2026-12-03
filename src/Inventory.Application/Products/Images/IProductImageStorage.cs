namespace Inventory.Application.Products.Images;

public interface IProductImageStorage
{
    Task WriteAsync(string storageKey, Stream content, CancellationToken cancellationToken);
    Stream? OpenRead(string storageKey);
    void Delete(string storageKey);
}
