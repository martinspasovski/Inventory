using FluentValidation;
using Inventory.Application.Products.Update.Models;
using Inventory.Application.Products.Write;

namespace Inventory.Application.Products.Update;

public sealed class UpdateProduct(IProductMutationRepository repository, IValidator<UpdateProductCommand> validator)
{
    public async Task HandleAsync(
        int id,
        ProductEditCondition condition,
        UpdateProductCommand command,
        CancellationToken cancellationToken)
    {
        condition.RequireVersion();
        var product = condition.Match(await repository.LoadForUpdateAsync(id, cancellationToken));
        await validator.ValidateAndThrowAsync(command, cancellationToken);

        var categoryIds = command.CategoryIds!.Distinct().ToArray();
        var knownIds = await repository.FindCategoryIdsAsync(categoryIds, cancellationToken);
        ProductCategorySelection.EnsureKnown(categoryIds, knownIds);

        var changed = product.ReplaceEditableDetails(
            command.Price!.Value,
            command.QuantityInStock!.Value,
            command.Translations!.Select(input => input!.ToTranslation()),
            categoryIds);
        if (changed && !await repository.TrySaveUpdateAsync(product, cancellationToken))
        {
            throw new ProductMutationException(ProductMutationFailure.StaleEditVersion);
        }
    }
}
