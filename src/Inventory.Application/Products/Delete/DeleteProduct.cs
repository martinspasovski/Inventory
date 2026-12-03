using Inventory.Application.Products.Images;
using Inventory.Application.Products.Write;

namespace Inventory.Application.Products.Delete;

public sealed class DeleteProduct(IProductMutationRepository repository, IProductImageStorage storage)
{
    public async Task HandleAsync(int id, ProductEditCondition condition, CancellationToken cancellationToken)
    {
        condition.RequireVersion();
        var product = condition.Match(await repository.LoadForDeleteAsync(id, cancellationToken));
        var imageKeys = await repository.TryDeleteAsync(product, cancellationToken);
        if (imageKeys is null)
        {
            throw new ProductMutationException(ProductMutationFailure.StaleEditVersion);
        }

        foreach (var key in imageKeys)
        {
            storage.Delete(key);
        }
    }
}
