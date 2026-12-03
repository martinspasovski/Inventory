using FluentValidation;
using Inventory.Application.Categories;
using Inventory.Application.Categories.Models;
using Inventory.Application.DatabaseHealth;
using Inventory.Application.Products.Create;
using Inventory.Application.Products.Create.Models;
using Inventory.Application.Products.Delete;
using Inventory.Application.Products.Details;
using Inventory.Application.Products.Images;
using Inventory.Application.Products.List;
using Inventory.Application.Products.List.Models;
using Inventory.Application.Products.Update;
using Inventory.Application.Products.Update.Models;
using Microsoft.Extensions.DependencyInjection;

namespace Inventory.Application;

public static class ApplicationServices
{
    public static IServiceCollection AddInventoryApplication(this IServiceCollection services)
    {
        services.AddScoped<GetDatabaseHealth>();
        services.AddScoped<CreateProduct>();
        services.AddScoped<GetProductDetails>();
        services.AddScoped<ListProducts>();
        services.AddScoped<UpdateProduct>();
        services.AddScoped<DeleteProduct>();
        services.AddScoped<ProductGallery>();
        services.AddScoped<ListCategories>();
        services.AddScoped<CreateCategory>();
        services.AddScoped<RenameCategory>();
        services.AddScoped<IValidator<CreateProductCommand>, CreateProductValidator>();
        services.AddScoped<IValidator<ProductListQuery>, ProductListQueryValidator>();
        services.AddScoped<IValidator<UpdateProductCommand>, UpdateProductValidator>();
        services.AddScoped<IValidator<CategoryNameInput>, CategoryNameValidator>();

        return services;
    }
}
