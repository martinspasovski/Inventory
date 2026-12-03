using Inventory.Api.Controllers;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi.Models;

namespace Inventory.Api.OpenApi;

internal sealed class ProductEditHeadersTransformer : IOpenApiOperationTransformer
{
    public Task TransformAsync(
        OpenApiOperation operation,
        OpenApiOperationTransformerContext context,
        CancellationToken cancellationToken)
    {
        if (context.Description.ActionDescriptor is not ControllerActionDescriptor action ||
            action.ControllerTypeInfo.AsType() != typeof(ProductsController))
        {
            return Task.CompletedTask;
        }

        if (action.MethodInfo.Name is nameof(ProductsController.Update) or nameof(ProductsController.Delete))
        {
            operation.Parameters ??= [];
            operation.Parameters.Add(new OpenApiParameter
            {
                Name = "If-Match",
                In = ParameterLocation.Header,
                Required = true,
                Description = "The quoted product ETag returned by GET /products/{id}.",
                Schema = new OpenApiSchema { Type = "string" }
            });
        }
        else if (action.MethodInfo.Name == nameof(ProductsController.Get) &&
                 operation.Responses.TryGetValue("200", out var response))
        {
            response.Headers ??= new Dictionary<string, OpenApiHeader>();
            response.Headers["ETag"] = new OpenApiHeader
            {
                Description = "The edit token for conditional updates and deletes.",
                Schema = new OpenApiSchema { Type = "string" }
            };
        }

        return Task.CompletedTask;
    }
}
