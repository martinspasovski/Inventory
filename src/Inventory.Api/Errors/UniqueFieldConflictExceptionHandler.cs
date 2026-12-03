using System.Text.Json;
using Inventory.Application.Errors;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace Inventory.Api.Errors;

internal sealed class UniqueFieldConflictExceptionHandler : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        if (exception is not UniqueFieldConflictException conflict)
        {
            return false;
        }

        var problem = new ValidationProblemDetails(new Dictionary<string, string[]>
        {
            [JsonNamingPolicy.CamelCase.ConvertName(conflict.FieldName)] = [conflict.Message]
        })
        {
            Status = StatusCodes.Status409Conflict,
            Title = conflict.Title
        };

        await Results.Problem(problem).ExecuteAsync(httpContext);
        return true;
    }
}
