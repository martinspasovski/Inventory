using Inventory.Application.Products.List.Models;

namespace Inventory.Application.Products.List;

public interface IProductListRepository
{
    Task<ProductListPage> ListAsync(ProductListCriteria criteria, CancellationToken cancellationToken);
}
