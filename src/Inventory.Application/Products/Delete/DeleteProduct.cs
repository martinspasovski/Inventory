using Inventory.Application.Products.Write;

namespace Inventory.Application.Products.Delete;

public sealed class DeleteProduct(IProductMutationRepository repository)
{
    public async Task HandleAsync(int id, ProductEditCondition condition, CancellationToken cancellationToken)
    {
        condition.RequireVersion();
        var product = condition.Match(await repository.LoadForDeleteAsync(id, cancellationToken));
        if (!await repository.TryDeleteAsync(product, cancellationToken))
        {
            throw new ProductMutationException(ProductMutationFailure.StaleEditVersion);
        }
    }
}
