using Inventory.Application.Errors;
using Inventory.Domain.Products;

namespace Inventory.Application.Products.Create;

public sealed class DuplicateSkuException()
    : UniqueFieldConflictException(nameof(Product.Sku), "SKU already exists.", "This SKU is already in use.");
