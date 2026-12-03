using Inventory.Api.Http;
using Inventory.Api.Mappings;
using Inventory.Api.Models.Products;
using Inventory.Application.Products.Create;
using Inventory.Application.Products.Delete;
using Inventory.Application.Products.Details;
using Inventory.Application.Products.List;
using Inventory.Application.Products.Update;
using Microsoft.AspNetCore.Mvc;

namespace Inventory.Api.Controllers;

[ApiController]
[Route("products")]
public sealed class ProductsController(
    CreateProduct createProduct,
    GetProductDetails getProductDetails,
    ListProducts listProducts,
    UpdateProduct updateProduct,
    DeleteProduct deleteProduct) : ControllerBase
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

    [HttpGet("{id:int}")]
    [ProducesResponseType<ProductDetailsResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ProductDetailsResponse>> Get(
        int id,
        [FromQuery] string? language,
        CancellationToken cancellationToken)
    {
        var result = await getProductDetails.HandleAsync(id, language, cancellationToken);
        if (result is null)
        {
            return NotFound();
        }

        // The edit token stays valid when gallery metadata changes.
        Response.Headers.CacheControl = "no-store";
        Response.Headers.ETag = ProductEditHeaders.Format(result.Product.Version);
        return ProductMapping.ToDetailsResponse(result);
    }

    [HttpGet]
    [ProducesResponseType<ProductListResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ProductListResponse>> List(
        [FromQuery] ProductListRequest request,
        CancellationToken cancellationToken)
    {
        var result = await listProducts.HandleAsync(ProductMapping.ToQuery(request), cancellationToken);
        return ProductMapping.ToListResponse(result);
    }

    [HttpPut("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status412PreconditionFailed)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status428PreconditionRequired)]
    public async Task<IActionResult> Update(int id, UpdateProductRequest request, CancellationToken cancellationToken)
    {
        await updateProduct.HandleAsync(
            id, ProductEditHeaders.ParseIfMatch(Request.Headers.IfMatch), ProductMapping.ToCommand(request), cancellationToken);
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status412PreconditionFailed)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status428PreconditionRequired)]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        await deleteProduct.HandleAsync(id, ProductEditHeaders.ParseIfMatch(Request.Headers.IfMatch), cancellationToken);
        return NoContent();
    }
}
