using Inventory.Api.Http;
using Inventory.Api.Models.Products;
using Inventory.Application.Products.Images;
using Microsoft.AspNetCore.Mvc;

namespace Inventory.Api.Controllers;

[ApiController]
[Route(ProductImageUrls.GalleryRoute)]
public sealed class ProductImagesController(ProductGallery gallery) : ControllerBase
{
    private const string MultipartForm = "multipart/form-data";
    private const string ContentTypeOptionsHeader = "X-Content-Type-Options";
    private const string DisableContentSniffing = "nosniff";
    private const string ContentSecurityPolicyHeader = "Content-Security-Policy";
    private const string UploadedContentPolicy = "sandbox; default-src 'none'";

    [HttpPost]
    [Consumes(MultipartForm)]
    [TypeFilter(typeof(ProductImageRequestLimitFilter))]
    [ProducesResponseType<UploadedProductImageResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status413PayloadTooLarge)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status415UnsupportedMediaType)]
    public async Task<ActionResult<UploadedProductImageResponse>> Upload(
        int id, IFormFile? file, CancellationToken cancellationToken)
    {
        var form = await Request.ReadFormAsync(cancellationToken);
        var selected = form.Files.Count == 1 ? file : null;
        await using var content = selected?.OpenReadStream();
        var image = await gallery.UploadAsync(id, content, selected?.Length ?? 0, selected?.ContentType, cancellationToken);
        var response = new UploadedProductImageResponse(image.Id, ProductImageUrls.ForImage(image.ProductId, image.Id));
        return Created(response.Url, response);
    }

    [HttpGet("{imageId:int}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Read(int id, int imageId, CancellationToken cancellationToken)
    {
        var image = await gallery.ReadAsync(id, imageId, cancellationToken);
        Response.Headers[ContentTypeOptionsHeader] = DisableContentSniffing;
        Response.Headers[ContentSecurityPolicyHeader] = UploadedContentPolicy;
        return File(image.Content, image.ContentType);
    }

    [HttpDelete("{imageId:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(int id, int imageId, CancellationToken cancellationToken)
    {
        await gallery.DeleteAsync(id, imageId, cancellationToken);
        return NoContent();
    }
}
