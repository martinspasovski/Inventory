using FluentValidation;
using Inventory.Api.Errors;
using Inventory.Application.DatabaseHealth;
using Inventory.Application.Products.Create;
using Inventory.Application.Products.Create.Models;
using Inventory.Application.Products.Details;
using Inventory.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ValidationExceptionHandler>();
builder.Services.AddExceptionHandler<DuplicateSkuExceptionHandler>();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<GetDatabaseHealth>();
builder.Services.AddScoped<CreateProduct>();
builder.Services.AddScoped<GetProductDetails>();
builder.Services.AddScoped<IValidator<CreateProductCommand>, CreateProductValidator>();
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
