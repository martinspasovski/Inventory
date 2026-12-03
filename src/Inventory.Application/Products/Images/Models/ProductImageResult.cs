namespace Inventory.Application.Products.Images.Models;

public sealed record UploadedProductImage(int Id, int ProductId);

public sealed record StoredProductImage(Stream Content, string ContentType);
