using Inventory.Application.Products.Details;
using Inventory.Application.Products.Details.Models;
using Inventory.Domain.Products;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Infrastructure.Persistence.Repositories.Products;

internal sealed class SqlProductDetailsRepository(InventoryDbContext context) : IProductDetailsRepository
{
    public Task<ProductDetails?> FindAsync(int id, CancellationToken cancellationToken) =>
        context.Products
        .AsNoTracking()
        .AsSingleQuery()
            .Where(product => product.Id == id)
            .Select(product => new ProductDetails(
                product.Id,
                product.Sku,
                product.Price,
                product.QuantityInStock,
                product.Version,
                product.Translations.OrderBy(translation => translation.LanguageCode)
                    .Select(translation => new ProductTranslationDetails(
                        translation.LanguageCode, translation.Name, translation.Description)).ToList(),
                (from assignment in context.Set<ProductCategory>()
                 join category in context.Categories on assignment.CategoryId equals category.Id
                 where assignment.ProductId == product.Id
                 orderby category.Id
                 select new ProductCategoryDetails(category.Id, category.Name)).ToList(),
                context.ProductImages.Where(image => image.ProductId == product.Id)
                    .OrderBy(image => image.Id)
                    .Select(image => new ProductImageDetails(image.Id, image.ProductId)).ToList()))
            .SingleOrDefaultAsync(cancellationToken);
}
