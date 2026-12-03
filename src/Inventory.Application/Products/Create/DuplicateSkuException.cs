namespace Inventory.Application.Products.Create;

public sealed class DuplicateSkuException() : Exception("This SKU is already in use.");
