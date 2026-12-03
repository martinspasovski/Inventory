using Inventory.Api.Mappings;
using Inventory.Api.Models.Products;
using Inventory.Application.Products.Create;
using Microsoft.AspNetCore.Mvc;

namespace Inventory.Api.Controllers;

[ApiController]
[Route("products")]
public sealed class ProductsController(CreateProduct createProduct) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType<CreatedProductResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<CreatedProductResponse>> Create(
        CreateProductRequest request,
        CancellationToken cancellationToken)
    {
        var product = await createProduct.HandleAsync(ProductMapping.ToCommand(request), cancellationToken);
        return Created($"/products/{product.Id}", ProductMapping.ToResponse(product));
    }
}
