using Inventory.Api.Mappings;
using Inventory.Api.Models.Categories;
using Inventory.Application.Categories;
using Microsoft.AspNetCore.Mvc;

namespace Inventory.Api.Controllers;

[ApiController]
[Route("categories")]
public sealed class CategoriesController(
    ListCategories listCategories,
    CreateCategory createCategory,
    RenameCategory renameCategory) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<CategoryResponse[]>(StatusCodes.Status200OK)]
    public async Task<ActionResult<CategoryResponse[]>> List(CancellationToken cancellationToken)
    {
        var categories = await listCategories.HandleAsync(cancellationToken);
        return CategoryMapping.ToResponse(categories);
    }

    [HttpPost]
    [ProducesResponseType<CategoryResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<CategoryResponse>> Create(
        CategoryNameRequest request,
        CancellationToken cancellationToken)
    {
        var category = await createCategory.HandleAsync(CategoryMapping.ToInput(request), cancellationToken);
        return StatusCode(StatusCodes.Status201Created, CategoryMapping.ToResponse(category));
    }

    [HttpPut("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Rename(int id, CategoryNameRequest request, CancellationToken cancellationToken)
    {
        var renamed = await renameCategory.HandleAsync(id, CategoryMapping.ToInput(request), cancellationToken);
        if (!renamed)
        {
            return NotFound();
        }

        return NoContent();
    }
}
