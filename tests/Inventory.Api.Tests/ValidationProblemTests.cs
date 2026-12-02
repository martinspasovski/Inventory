using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FluentValidation;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.EventLog;
using Xunit;

namespace Inventory.Api.Tests;

public sealed class ValidationProblemTests
{
    [Fact]
    public async Task ValidationFailure_ReturnsFieldLevelProblemDetails()
    {
        await using var factory = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder => builder
                .UseEnvironment("Development")
                .ConfigureLogging(logging =>
                {
                    if (OperatingSystem.IsWindows())
                    {
                        logging.AddFilter<EventLogLoggerProvider>(_ => false);
                    }
                })
                .ConfigureTestServices(services => services.AddControllers()
                    .AddApplicationPart(typeof(ValidationProbeController).Assembly)));
        using var client = factory.CreateClient();

        using var response = await client.PostAsJsonAsync(
            "/test/validation", new ValidationProbeController.ValidationInput(""));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        using var problem = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("Name is required.", problem.RootElement.GetProperty("errors").GetProperty("name")[0].GetString());
    }
}

[ApiController]
[Route("test/validation")]
public sealed class ValidationProbeController : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Post(ValidationInput request, CancellationToken cancellationToken)
    {
        var validator = new InlineValidator<ValidationInput>();
        validator.RuleFor(input => input.Name).NotEmpty().OverridePropertyName("name")
            .WithMessage("Name is required.");
        await validator.ValidateAndThrowAsync(request, cancellationToken);
        return NoContent();
    }

    public sealed record ValidationInput(string Name);
}
