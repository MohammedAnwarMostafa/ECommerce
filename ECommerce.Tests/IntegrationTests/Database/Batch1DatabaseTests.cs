using ECommerce.DAL.Data;
using ECommerce.DAL.Entities;
using Microsoft.EntityFrameworkCore;

namespace ECommerce.Tests.IntegrationTests.Database;

public class Batch1DatabaseTests : IAsyncLifetime
{
    private const string TestConnectionString =
        "Server=(localdb)\\MSSQLLocalDB;Database=ECommerceDb_Batch1Tests;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True";

    private AppDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlServer(TestConnectionString)
            .Options;

        return new AppDbContext(options);
    }

    public async Task InitializeAsync()
    {
        await using var context = CreateContext();
        await context.Database.EnsureDeletedAsync();
        await context.Database.MigrateAsync();
    }

    public async Task DisposeAsync()
    {
        await using var context = CreateContext();
        await context.Database.EnsureDeletedAsync();
    }

    [Fact]
    public async Task CreateCategory_WithValidData_ShouldSucceed()
    {
        await using var context = CreateContext();
        var category = new Category { Name = "Electronics", IsActive = true };

        context.Categories.Add(category);
        await context.SaveChangesAsync();

        Assert.True(category.Id > 0);
    }

    [Fact]
    public async Task CreateCategory_WithoutName_ShouldBeRejected()
    {
        await using var context = CreateContext();
        var category = new Category { Name = null!, IsActive = true };

        context.Categories.Add(category);

        await Assert.ThrowsAsync<DbUpdateException>(() => context.SaveChangesAsync());
    }

    [Fact]
    public async Task CreateSubCategory_WithValidParent_ShouldSucceed()
    {
        await using var context = CreateContext();
        var parent = new Category { Name = "Clothes", IsActive = true };
        context.Categories.Add(parent);
        await context.SaveChangesAsync();

        var child = new Category
        {
            Name = "Men",
            ParentCategoryId = parent.Id,
            IsActive = true
        };
        context.Categories.Add(child);
        await context.SaveChangesAsync();

        Assert.Equal(parent.Id, child.ParentCategoryId);
    }

    [Fact]
    public async Task UpdateCategory_WithSelfAsParent_ShouldBeRejected()
    {
        await using var context = CreateContext();
        var category = new Category { Name = "SelfRef", IsActive = true };
        context.Categories.Add(category);
        await context.SaveChangesAsync();

        category.ParentCategoryId = category.Id;

        await Assert.ThrowsAsync<DbUpdateException>(() => context.SaveChangesAsync());
    }

    [Fact]
    public async Task CreateProduct_WithValidCategory_ShouldSucceed()
    {
        await using var context = CreateContext();
        var category = new Category { Name = "Sportswear", IsActive = true };
        context.Categories.Add(category);
        await context.SaveChangesAsync();

        var product = new Product
        {
            CategoryId = category.Id,
            Name = "Nike T-Shirt",
            Slug = "nike-t-shirt",
            IsActive = true
        };
        context.Products.Add(product);
        await context.SaveChangesAsync();

        Assert.True(product.Id > 0);
    }

    [Fact]
    public async Task CreateProduct_WithoutCategory_ShouldBeRejected()
    {
        await using var context = CreateContext();
        var product = new Product
        {
            CategoryId = 99999,
            Name = "Orphan Product",
            Slug = "orphan-product",
            IsActive = true
        };
        context.Products.Add(product);

        await Assert.ThrowsAsync<DbUpdateException>(() => context.SaveChangesAsync());
    }

    [Fact]
    public async Task CreateProduct_WithDuplicateSlug_ShouldBeRejected()
    {
        await using var context = CreateContext();
        var category = new Category { Name = "Shoes", IsActive = true };
        context.Categories.Add(category);
        await context.SaveChangesAsync();

        context.Products.Add(new Product
        {
            CategoryId = category.Id,
            Name = "Runner 1",
            Slug = "runner-shoe",
            IsActive = true
        });
        await context.SaveChangesAsync();

        context.Products.Add(new Product
        {
            CategoryId = category.Id,
            Name = "Runner 2",
            Slug = "runner-shoe",
            IsActive = true
        });

        await Assert.ThrowsAsync<DbUpdateException>(() => context.SaveChangesAsync());
    }

    [Fact]
    public async Task CreateProductImages_MultipleForSameProduct_ShouldSucceed()
    {
        await using var context = CreateContext();
        var category = new Category { Name = "Bags", IsActive = true };
        context.Categories.Add(category);
        await context.SaveChangesAsync();

        var product = new Product
        {
            CategoryId = category.Id,
            Name = "Backpack",
            Slug = "backpack",
            IsActive = true
        };
        context.Products.Add(product);
        await context.SaveChangesAsync();

        context.ProductImages.AddRange(
            new ProductImage { ProductId = product.Id, ImageUrl = "/img/1.jpg", IsPrimary = true, DisplayOrder = 0 },
            new ProductImage { ProductId = product.Id, ImageUrl = "/img/2.jpg", IsPrimary = false, DisplayOrder = 1 }
        );
        await context.SaveChangesAsync();

        var count = await context.ProductImages.CountAsync(pi => pi.ProductId == product.Id);
        Assert.Equal(2, count);
    }

    [Fact]
    public async Task CreateProductImages_MoreThanOnePrimary_ShouldBeRejected()
    {
        await using var context = CreateContext();
        var category = new Category { Name = "Watches", IsActive = true };
        context.Categories.Add(category);
        await context.SaveChangesAsync();

        var product = new Product
        {
            CategoryId = category.Id,
            Name = "Smart Watch",
            Slug = "smart-watch",
            IsActive = true
        };
        context.Products.Add(product);
        await context.SaveChangesAsync();

        context.ProductImages.Add(new ProductImage
        {
            ProductId = product.Id,
            ImageUrl = "/img/primary1.jpg",
            IsPrimary = true,
            DisplayOrder = 0
        });
        await context.SaveChangesAsync();

        context.ProductImages.Add(new ProductImage
        {
            ProductId = product.Id,
            ImageUrl = "/img/primary2.jpg",
            IsPrimary = true,
            DisplayOrder = 1
        });

        await Assert.ThrowsAsync<DbUpdateException>(() => context.SaveChangesAsync());
    }

    [Fact]
    public async Task DeleteCategory_WithProducts_ShouldBeRejected()
    {
        await using var context = CreateContext();
        var category = new Category { Name = "Books", IsActive = true };
        context.Categories.Add(category);
        await context.SaveChangesAsync();

        context.Products.Add(new Product
        {
            CategoryId = category.Id,
            Name = "Clean Architecture",
            Slug = "clean-architecture",
            IsActive = true
        });
        await context.SaveChangesAsync();

        await using var deleteContext = CreateContext();
        var categoryToDelete = await deleteContext.Categories.SingleAsync(c => c.Id == category.Id);
        deleteContext.Categories.Remove(categoryToDelete);

        await Assert.ThrowsAsync<DbUpdateException>(() => deleteContext.SaveChangesAsync());
    }
}
