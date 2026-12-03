using FluentValidation;
using FluentValidation.Results;
using Inventory.Application.Products.Create.Models;
using Inventory.Domain.Products;

namespace Inventory.Application.Products.Create;

public sealed class CreateProduct(ICreateProductRepository repository, IValidator<CreateProductCommand> validator)
{
    public async Task<CreatedProduct> HandleAsync(CreateProductCommand command, CancellationToken cancellationToken)
    {
        await validator.ValidateAndThrowAsync(command, cancellationToken);

        int[] categoryIds = command.CategoryIds?.Distinct().ToArray() ?? [];
        var categories = await repository.FindCategoriesAsync(categoryIds, cancellationToken);
        if (categories.Count != categoryIds.Length)
        {
            var missingIds = categoryIds.Except(categories.Select(category => category.Id));
            throw new ValidationException([
                new ValidationFailure("categoryIds", $"Unknown category IDs: {string.Join(", ", missingIds)}.")
            ]);
        }

        var product = new Product(
            command.Sku!,
            command.Price!.Value,
            command.QuantityInStock!.Value,
            command.Translations!.Select(input => new ProductTranslation(
                ProductLanguages.Normalize(input!.LanguageCode)!,
                input.Name!.Trim(),
                input.Description)),
            categoryIds);

        if (!await repository.TryAddAsync(product, cancellationToken))
        {
            throw new DuplicateSkuException();
        }

        return new CreatedProduct(
            product.Id,
            product.Sku,
            product.Price,
            product.QuantityInStock,
            product.Translations.Select(translation => new CreatedTranslation(
                translation.LanguageCode, translation.Name, translation.Description)).ToArray(),
            categories);
    }
}
