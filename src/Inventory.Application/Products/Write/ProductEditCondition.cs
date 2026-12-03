using Inventory.Domain.Products;

namespace Inventory.Application.Products.Write;

public sealed class ProductEditCondition(IReadOnlyList<string>? strongVersions)
{
    public void RequireVersion()
    {
        if (strongVersions is null)
        {
            throw new ProductMutationException(ProductMutationFailure.MissingEditVersion);
        }
    }

    public Product Match(Product? product)
    {
        if (product is null)
        {
            throw new ProductMutationException(ProductMutationFailure.NotFound);
        }

        if (strongVersions?.Contains(Convert.ToBase64String(product.Version), StringComparer.Ordinal) != true)
        {
            throw new ProductMutationException(ProductMutationFailure.StaleEditVersion);
        }

        return product;
    }
}
