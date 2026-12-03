using Inventory.Application.Products.Create.Models;
using Inventory.Domain.Products;

namespace Inventory.Application.Products.Create;

public interface ICreateProductRepository
{
    Task<IReadOnlyList<AssignedCategory>> FindCategoriesAsync(int[] categoryIds, CancellationToken cancellationToken);

    // False means that the SKU is already assigned to another product.
    Task<bool> TryAddAsync(Product product, CancellationToken cancellationToken);
}
