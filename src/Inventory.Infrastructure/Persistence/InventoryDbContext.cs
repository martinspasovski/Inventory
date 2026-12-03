using Inventory.Domain.Categories;
using Inventory.Domain.Products;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Infrastructure.Persistence;

public sealed class InventoryDbContext(DbContextOptions<InventoryDbContext> options) : DbContext(options)
{
    internal const string ProductSkuIndex = "IX_Products_Sku";
    internal const string CategoryNameIndex = "IX_Categories_Name";
    internal const string ProductTranslationLanguageIndex = "IX_ProductTranslations_ProductId_LanguageCode";
    internal const string ProductCategoryAssignmentIndex = "IX_ProductCategories_ProductId_CategoryId";

    public DbSet<Product> Products => Set<Product>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<ProductImage> ProductImages => Set<ProductImage>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var products = modelBuilder.Entity<Product>();
        products.ToTable("Products", table =>
        {
            table.HasCheckConstraint("CK_Products_Price", "[Price] >= 0");
            table.HasCheckConstraint("CK_Products_QuantityInStock", "[QuantityInStock] >= 0");
        });
        products.Property(product => product.Sku).HasMaxLength(64).IsUnicode(false);
        products.Property(product => product.Price).HasPrecision(18, 2);
        products.Property(product => product.Version).IsRowVersion();
        products.HasIndex(product => product.Sku).IsUnique().HasDatabaseName(ProductSkuIndex);
        products.HasMany(product => product.Translations).WithOne()
            .HasForeignKey(translation => translation.ProductId);
        products.HasMany(product => product.Categories).WithOne()
            .HasForeignKey(assignment => assignment.ProductId);

        var translations = modelBuilder.Entity<ProductTranslation>().ToTable("ProductTranslations");
        translations.Property(translation => translation.LanguageCode).HasMaxLength(2).IsUnicode(false);
        translations.Property(translation => translation.Name).HasMaxLength(200);
        translations.Property(translation => translation.Description).HasMaxLength(2000);
        translations.HasIndex(translation => new { translation.ProductId, translation.LanguageCode })
            .IsUnique().HasDatabaseName(ProductTranslationLanguageIndex);

        var assignments = modelBuilder.Entity<ProductCategory>().ToTable("ProductCategories");
        assignments.HasIndex(assignment => new { assignment.ProductId, assignment.CategoryId })
            .IsUnique().HasDatabaseName(ProductCategoryAssignmentIndex);
        assignments.HasIndex(assignment => new { assignment.CategoryId, assignment.ProductId });
        assignments.HasOne<Category>().WithMany().HasForeignKey(assignment => assignment.CategoryId)
            .OnDelete(DeleteBehavior.Restrict);

        var categories = modelBuilder.Entity<Category>().ToTable("Categories");
        categories.Property(category => category.Name).HasMaxLength(Category.NameMaxLength)
            .UseCollation("Latin1_General_100_CI_AS");
        categories.HasIndex(category => category.Name).IsUnique().HasDatabaseName(CategoryNameIndex);
        categories.HasData(
            new { Id = 1, Name = "Tools", CreatedOn = DateTimeOffset.UnixEpoch, ModifiedOn = DateTimeOffset.UnixEpoch },
            new { Id = 2, Name = "Safety Equipment", CreatedOn = DateTimeOffset.UnixEpoch, ModifiedOn = DateTimeOffset.UnixEpoch });

        var images = modelBuilder.Entity<ProductImage>().ToTable("ProductImages");
        images.Property(image => image.StorageKey).HasMaxLength(ProductImage.StorageKeyMaxLength).IsUnicode(false);
        images.Property(image => image.ContentType).HasMaxLength(ProductImage.ContentTypeMaxLength).IsUnicode(false);
        images.HasIndex(image => new { image.ProductId, image.Id });
        images.HasOne<Product>().WithMany().HasForeignKey(image => image.ProductId);
    }
}
