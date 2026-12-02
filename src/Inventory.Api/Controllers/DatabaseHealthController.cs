using Inventory.Application.DatabaseHealth;
using Microsoft.AspNetCore.Mvc;
using Riok.Mapperly.Abstractions;

namespace Inventory.Api.Controllers;

[ApiController]
[Route("health/database")]
public sealed partial class DatabaseHealthController(GetDatabaseHealth query) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<DatabaseHealthResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<DatabaseHealthResponse>> Get(CancellationToken cancellationToken)
    {
        var result = await query.HandleAsync(cancellationToken);
        if (!result.DatabaseAvailable)
        {
            return Problem(
                statusCode: StatusCodes.Status503ServiceUnavailable,
                title: "Inventory database is unavailable.");
        }

        return DatabaseHealthMapping.ToResponse(result);
    }
}

public sealed record DatabaseHealthResponse(bool DatabaseAvailable);

[Mapper]
internal static partial class DatabaseHealthMapping
{
    public static partial DatabaseHealthResponse ToResponse(DatabaseHealthResult result);
}
