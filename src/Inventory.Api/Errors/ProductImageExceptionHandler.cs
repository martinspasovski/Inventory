using Inventory.Application.Products.Images;
using Microsoft.AspNetCore.Diagnostics;

namespace Inventory.Api.Errors;

internal sealed class ProductImageExceptionHandler : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        if (exception is BadHttpRequestException { StatusCode: StatusCodes.Status413PayloadTooLarge })
        {
            await Results.Problem(
                statusCode: StatusCodes.Status413PayloadTooLarge,
                title: "The request body is too large.").ExecuteAsync(httpContext);
            return true;
        }

        if (exception is not ProductImageException image)
        {
            return false;
        }

        var status = image.Failure switch
        {
            ProductImageFailure.ProductNotFound or ProductImageFailure.ImageNotFound => StatusCodes.Status404NotFound,
            ProductImageFailure.InvalidUpload => StatusCodes.Status400BadRequest,
            ProductImageFailure.FileTooLarge => StatusCodes.Status413PayloadTooLarge,
            ProductImageFailure.GalleryFull => StatusCodes.Status409Conflict,
            _ => throw new ArgumentOutOfRangeException(nameof(exception))
        };
        await Results.Problem(statusCode: status, title: image.Message).ExecuteAsync(httpContext);
        return true;
    }
}
