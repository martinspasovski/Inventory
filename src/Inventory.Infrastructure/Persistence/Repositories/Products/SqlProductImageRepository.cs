using System.Data.Common;
using Inventory.Application.Products.Images;
using Inventory.Domain.Products;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Inventory.Infrastructure.Persistence.Repositories.Products;

internal sealed partial class SqlProductImageRepository(
    InventoryDbContext context,
    IProductImageStorage storage,
    IOptions<ProductImageOptions> options,
    ILogger<SqlProductImageRepository> logger) : IProductImageRepository
{
    public async Task<ImageAddResult> TryAddAsync(ProductImage image, CancellationToken cancellationToken)
    {
        var count = await context.Products.Where(product => product.Id == image.ProductId)
            .Select(product => (int?)context.ProductImages.Count(item => item.ProductId == product.Id))
            .SingleOrDefaultAsync(cancellationToken);
        if (count is null)
        {
            return ImageAddResult.ProductNotFound;
        }

        if (count.Value >= options.Value.MaximumImages)
        {
            return ImageAddResult.GalleryFull;
        }

        context.ProductImages.Add(image);
        await context.SaveChangesAsync(cancellationToken);
        return ImageAddResult.Added;
    }

    public Task<ProductImage?> FindAsync(int productId, int imageId, CancellationToken cancellationToken)
    {
        return context.ProductImages.AsNoTracking()
            .SingleOrDefaultAsync(image => image.Id == imageId && image.ProductId == productId, cancellationToken);
    }

    public async Task<string?> DeleteAsync(int productId, int imageId, CancellationToken cancellationToken)
    {
        var image = await context.ProductImages.SingleOrDefaultAsync(
            item => item.Id == imageId && item.ProductId == productId, cancellationToken);
        if (image is null)
        {
            return null;
        }

        context.ProductImages.Remove(image);
        try
        {
            await context.SaveChangesAsync(cancellationToken);
            return image.StorageKey;
        }
        catch (DbUpdateConcurrencyException)
        {
            return null;
        }
    }

    public async Task<ProductImage?> ResolveFailedUploadAsync(string storageKey)
    {
        // Discard tracked inserts. An interrupted commit may still have reached SQL Server.
        context.ChangeTracker.Clear();
        try
        {
            var committed = await context.ProductImages.AsNoTracking()
                .SingleOrDefaultAsync(image => image.StorageKey == storageKey);
            if (committed is not null)
            {
                return committed;
            }

            storage.Delete(storageKey);
        }
        catch (Exception exception) when (exception is DbException or DbUpdateException or InvalidOperationException)
        {
            LogUploadRecoveryFailure(logger, storageKey, exception);
        }

        return null;
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Could not reconcile failed product image upload {StorageKey}.")]
    private static partial void LogUploadRecoveryFailure(ILogger logger, string storageKey, Exception exception);
}
