namespace Inventory.Application.Products.Write;

public sealed class ProductMutationException(ProductMutationFailure failure)
    : Exception($"Product mutation failed: {failure}.")
{
    public ProductMutationFailure Failure { get; } = failure;
}

public enum ProductMutationFailure
{
    NotFound,
    MissingEditVersion,
    StaleEditVersion
}
