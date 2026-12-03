using Inventory.Domain.Products;

namespace Inventory.Application.Products.Write;

public interface IProductMutationRepository
{
    Task<Product?> LoadForUpdateAsync(int id, CancellationToken cancellationToken);
    Task<Product?> LoadForDeleteAsync(int id, CancellationToken cancellationToken);
    Task<IReadOnlyList<int>> FindCategoryIdsAsync(int[] ids, CancellationToken cancellationToken);
    Task<bool> TrySaveUpdateAsync(Product product, CancellationToken cancellationToken);
    Task<IReadOnlyList<string>?> TryDeleteAsync(Product product, CancellationToken cancellationToken);
}
