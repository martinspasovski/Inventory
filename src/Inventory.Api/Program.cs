using Inventory.Api.Errors;
using Inventory.Api.OpenApi;
using Inventory.Application;
using Inventory.Application.Products.Images;
using Inventory.Infrastructure;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.Extensions.Options;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddOpenApi(options => options.AddOperationTransformer<ProductEditHeadersTransformer>());
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ValidationExceptionHandler>();
builder.Services.AddExceptionHandler<UniqueFieldConflictExceptionHandler>();
builder.Services.AddExceptionHandler<ProductMutationExceptionHandler>();
builder.Services.AddExceptionHandler<ProductImageExceptionHandler>();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddInventoryApplication();
builder.Services.AddInventoryPersistence(provider =>
    provider.GetRequiredService<IConfiguration>().GetConnectionString("Inventory"));
builder.Services.AddOptions<ProductImageOptions>()
    .BindConfiguration(ProductImageOptions.SectionName)
    .Validate(options => !string.IsNullOrWhiteSpace(options.Path), "ImageStorage:Path must be set.")
    .Validate(options => options.MaximumImages > 0, "ImageStorage:MaximumImages must be positive.")
    .Validate(options => options.MaximumFileMebibytes > 0, "ImageStorage:MaximumFileMebibytes must be positive.")
    .ValidateOnStart();
builder.Services.AddOptions<FormOptions>()
    .Configure<IOptions<ProductImageOptions>>((form, images) =>
        form.MultipartBodyLengthLimit = images.Value.MaximumRequestBytes);
builder.Services.AddInventoryImageStorage(provider =>
{
    var path = provider.GetRequiredService<IOptions<ProductImageOptions>>().Value.Path;
    return Path.GetFullPath(path, provider.GetRequiredService<IHostEnvironment>().ContentRootPath);
});

var app = builder.Build();

app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwaggerUI(options => options.SwaggerEndpoint("/openapi/v1.json", "Inventory API v1"));
}

app.MapControllers();
app.Run();

public partial class Program;
