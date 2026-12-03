using Inventory.Application.Products.Write;
using Microsoft.AspNetCore.Diagnostics;

namespace Inventory.Api.Errors;

internal sealed class ProductMutationExceptionHandler : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        if (exception is not ProductMutationException mutation)
        {
            return false;
        }

        var (status, title) = mutation.Failure switch
        {
            ProductMutationFailure.NotFound => (StatusCodes.Status404NotFound, "Product not found."),
            ProductMutationFailure.MissingEditVersion => (StatusCodes.Status428PreconditionRequired, "Supply the product ETag in If-Match."),
            ProductMutationFailure.StaleEditVersion => (StatusCodes.Status412PreconditionFailed, "The product has changed. Reload it and try again."),
            _ => throw new ArgumentOutOfRangeException(nameof(exception))
        };
        await Results.Problem(statusCode: status, title: title).ExecuteAsync(httpContext);
        return true;
    }
}
