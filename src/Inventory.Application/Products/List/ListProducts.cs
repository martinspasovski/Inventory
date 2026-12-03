using FluentValidation;
using Inventory.Application.Products.List.Models;

namespace Inventory.Application.Products.List;

public sealed class ListProducts(IProductListRepository repository, IValidator<ProductListQuery> validator)
{
    public async Task<ProductListPage> HandleAsync(ProductListQuery query, CancellationToken cancellationToken)
    {
        await validator.ValidateAndThrowAsync(query, cancellationToken);

        return await repository.ListAsync(new ProductListCriteria(
            string.IsNullOrWhiteSpace(query.Search) ? null : query.Search.Trim(),
            query.CategoryId,
            ProductLanguages.Normalize(query.Language) ?? ProductLanguages.English,
            query.Page ?? 1,
            query.PageSize ?? 20), cancellationToken);
    }
}
