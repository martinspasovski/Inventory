using Inventory.Api.Errors;
using Inventory.Api.OpenApi;
using Inventory.Application;
using Inventory.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddOpenApi(options => options.AddOperationTransformer<ProductEditHeadersTransformer>());
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ValidationExceptionHandler>();
builder.Services.AddExceptionHandler<UniqueFieldConflictExceptionHandler>();
builder.Services.AddExceptionHandler<ProductMutationExceptionHandler>();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddInventoryApplication();
builder.Services.AddInventoryPersistence(provider =>
    provider.GetRequiredService<IConfiguration>().GetConnectionString("Inventory"));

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
