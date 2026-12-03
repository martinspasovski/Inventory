using Inventory.Application.Products.Images;
using Microsoft.Extensions.Logging;

namespace Inventory.Infrastructure.Images;

internal sealed partial class LocalProductImageStorage(string root, ILogger<LocalProductImageStorage> logger) : IProductImageStorage
{
    public async Task WriteAsync(string storageKey, Stream content, CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(root);
        var output = new FileStream(ResolvePath(storageKey), new FileStreamOptions
        {
            Mode = FileMode.CreateNew,
            Access = FileAccess.Write,
            Share = FileShare.None,
            Options = FileOptions.Asynchronous
        });

        try
        {
            await using (output)
            {
                await content.CopyToAsync(output, cancellationToken);
            }
        }
        catch
        {
            Delete(storageKey);
            throw;
        }
    }

    public Stream? OpenRead(string storageKey)
    {
        try
        {
            return new FileStream(ResolvePath(storageKey), FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete);
        }
        catch (Exception exception) when (exception is FileNotFoundException or DirectoryNotFoundException)
        {
            return null;
        }
    }

    public void Delete(string storageKey)
    {
        try
        {
            File.Delete(ResolvePath(storageKey));
        }
        catch (DirectoryNotFoundException)
        {
            // An absent directory also means there is no file left to delete.
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            LogImageDeletionFailure(logger, storageKey, exception);
        }
    }

    private string ResolvePath(string storageKey)
    {
        if (storageKey is "" or "." or ".." ||
            storageKey.Any(character => !char.IsAsciiLetterOrDigit(character) && character is not ('-' or '_' or '.')))
        {
            throw new IOException("The product image has an invalid storage key.");
        }

        return Path.Combine(root, storageKey);
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Could not delete product image file {StorageKey}.")]
    private static partial void LogImageDeletionFailure(ILogger logger, string storageKey, Exception exception);
}
