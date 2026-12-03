using Inventory.Application.Products.Details.Models;

namespace Inventory.Application.Products.Details;

public interface IProductDetailsRepository
{
    Task<ProductDetails?> FindAsync(int id, CancellationToken cancellationToken);
}
