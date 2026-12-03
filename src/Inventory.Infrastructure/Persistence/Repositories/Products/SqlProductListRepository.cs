using Inventory.Application.Products.List;
using Inventory.Application.Products.List.Models;
using Inventory.Domain.Products;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Infrastructure.Persistence.Repositories.Products;

internal sealed class SqlProductListRepository(InventoryDbContext context) : IProductListRepository
{
    private const string DisplayCollation = "Latin1_General_100_CI_AS";

    public async Task<ProductListPage> ListAsync(ProductListCriteria criteria, CancellationToken cancellationToken)
    {
        var matches = context.Products.AsNoTracking()
            .Select(product => new
            {
                Product = product,
                Name = product.Translations
                    .Where(translation => translation.LanguageCode == criteria.Language)
                    .Select(translation => translation.Name).FirstOrDefault()
                    ?? product.Translations
                        .Where(translation => translation.LanguageCode == criteria.FallbackLanguage)
                        .Select(translation => translation.Name).FirstOrDefault()!
            });

        if (criteria.CategoryId is int categoryId)
        {
            matches = matches.Where(row => row.Product.Categories.Any(assignment => assignment.CategoryId == categoryId));
        }

        if (criteria.Search is string search)
        {
            matches = matches.Where(row =>
                EF.Functions.Collate(row.Name, DisplayCollation).IndexOf(search) >= 0 ||
                EF.Functions.Collate(row.Product.Sku, DisplayCollation).IndexOf(search) >= 0);
        }

        var total = await matches.CountAsync(cancellationToken);
        var offset = (criteria.Page - 1L) * criteria.PageSize;
        if (offset >= total)
        {
            return new ProductListPage([], criteria.Page, criteria.PageSize, total);
        }

        var items = await matches
            .OrderBy(row => EF.Functions.Collate(row.Name, DisplayCollation))
            .ThenBy(row => row.Product.Id)
            .Skip((int)offset)
            .Take(criteria.PageSize)
            .Select(row => new ProductListItem(
                row.Product.Id,
                row.Name,
                row.Product.Sku,
                (from assignment in context.Set<ProductCategory>()
                 join category in context.Categories on assignment.CategoryId equals category.Id
                 where assignment.ProductId == row.Product.Id
                 orderby category.Id
                 select new ProductListCategory(category.Id, category.Name)).ToList(),
                row.Product.Price,
                row.Product.QuantityInStock,
                context.ProductImages.Where(image => image.ProductId == row.Product.Id)
                    .OrderBy(image => image.Id)
                    .Select(image => (int?)image.Id).FirstOrDefault()))
            .ToListAsync(cancellationToken);

        return new ProductListPage(items, criteria.Page, criteria.PageSize, total);
    }
}
