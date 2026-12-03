using Inventory.Application.Products.Create;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace Inventory.Api.Errors;

internal sealed class DuplicateSkuExceptionHandler : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        if (exception is not DuplicateSkuException conflict)
        {
            return false;
        }

        var problem = new ValidationProblemDetails(new Dictionary<string, string[]>
        {
            ["sku"] = [conflict.Message]
        })
        {
            Status = StatusCodes.Status409Conflict,
            Title = "SKU already exists."
        };

        await Results.Problem(problem).ExecuteAsync(httpContext);
        return true;
    }
}
