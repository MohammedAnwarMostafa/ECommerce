using ECommerce.DAL;
using ECommerce.DAL.Data;
using ECommerce.DAL.Entities;
using ECommerce.DAL.Enums;
using ECommerce.DAL.Identity;
using ECommerce.DAL.Repositories.Abstraction;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace ECommerce.Tests.IntegrationTests.Database;

public class RepositoryAndSeedTests : IAsyncLifetime
{
    private const string TestConnectionString =
        "Server=(localdb)\\MSSQLLocalDB;Database=ECommerceDb_RepoTests;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True";

    private ServiceProvider BuildServiceProvider()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDataAccess(TestConnectionString);
        return services.BuildServiceProvider();
    }

    public async Task InitializeAsync()
    {
        await using var sp = BuildServiceProvider();
        using var scope = sp.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await context.Database.EnsureDeletedAsync();
        await context.Database.MigrateAsync();
    }

    public async Task DisposeAsync()
    {
        await using var sp = BuildServiceProvider();
        using var scope = sp.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await context.Database.EnsureDeletedAsync();
    }

    [Fact]
    public async Task IdentitySeed_ShouldCreateRolesAndAdminUser_Idempotently()
    {
        await using var sp = BuildServiceProvider();
        using var scope = sp.CreateScope();

        await IdentitySeed.SeedAsync(scope.ServiceProvider, "admin@ecommerce.local", "Admin1234");
        await IdentitySeed.SeedAsync(scope.ServiceProvider, "admin@ecommerce.local", "Admin1234");

        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();

        Assert.True(await roleManager.RoleExistsAsync(IdentitySeed.AdminRole));
        Assert.True(await roleManager.RoleExistsAsync(IdentitySeed.CustomerRole));

        var admin = await userManager.FindByEmailAsync("admin@ecommerce.local");
        Assert.NotNull(admin);
        Assert.True(await userManager.IsInRoleAsync(admin, IdentitySeed.AdminRole));
    }

    [Fact]
    public async Task InventoryRepository_TryReserveAsync_UnderConcurrency_ShouldAllowOnlyOneWinner()
    {
        int variantId;
        await using (var sp = BuildServiceProvider())
        {
            using var scope = sp.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();

            var cat = new Category { Name = "Limited", IsActive = true };
            context.Categories.Add(cat);
            await context.SaveChangesAsync();

            var prod = new Product { CategoryId = cat.Id, Name = "Sneaker", Slug = "limited-sneaker", IsActive = true };
            context.Products.Add(prod);
            await context.SaveChangesAsync();

            var variant = new ProductVariant { ProductId = prod.Id, SKU = "LTD-001", Price = 500m, IsActive = true };
            context.ProductVariants.Add(variant);
            await context.SaveChangesAsync();

            context.Inventories.Add(new Inventory
            {
                VariantId = variant.Id,
                OnHandQuantity = 1,
                ReservedQuantity = 0
            });
            await context.SaveChangesAsync();
            variantId = variant.Id;
        }

        // 5 concurrent buyers attempt to reserve the last 1 item
        await using var rootSp = BuildServiceProvider();
        var tasks = Enumerable.Range(0, 5).Select(async _ =>
        {
            using var scope = rootSp.CreateScope();
            var invRepo = scope.ServiceProvider.GetRequiredService<IInventoryRepository>();
            return await invRepo.TryReserveAsync(variantId, 1);
        });

        var results = await Task.WhenAll(tasks);

        Assert.Equal(1, results.Count(r => r));
        Assert.Equal(4, results.Count(r => !r));

        using var verifyScope = rootSp.CreateScope();
        var verifyRepo = verifyScope.ServiceProvider.GetRequiredService<IInventoryRepository>();
        var available = await verifyRepo.GetAvailableQuantityAsync(variantId);
        Assert.Equal(0, available);
    }

    [Fact]
    public async Task ReservationRepository_ConvertAndRelease_ShouldBeIdempotent()
    {
        await using var sp = BuildServiceProvider();
        using var scope = sp.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var resRepo = scope.ServiceProvider.GetRequiredService<IReservationRepository>();

        var user = new AppUser
        {
            Id = "res-user-1",
            UserName = "res@test.com",
            NormalizedUserName = "RES@TEST.COM",
            Email = "res@test.com",
            NormalizedEmail = "RES@TEST.COM",
            FirstName = "Res",
            LastName = "User"
        };
        context.Users.Add(user);
        await context.SaveChangesAsync();

        var reservation = new InventoryReservation
        {
            UserId = user.Id,
            Status = ReservationStatus.Active,
            ExpiresAt = DateTime.UtcNow.AddMinutes(10)
        };
        await resRepo.AddAsync(reservation);
        await context.SaveChangesAsync();

        var firstRelease = await resRepo.ReleaseAsync(reservation.Id);
        var secondRelease = await resRepo.ReleaseAsync(reservation.Id);

        Assert.True(firstRelease);
        Assert.False(secondRelease);
    }

    [Fact]
    public async Task AddressRepository_SetDefaultAsync_ShouldSwitchDefaultCleanly()
    {
        await using var sp = BuildServiceProvider();
        using var scope = sp.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var addrRepo = scope.ServiceProvider.GetRequiredService<IAddressRepository>();

        var user = new AppUser
        {
            Id = "addr-user-1",
            UserName = "addr@test.com",
            NormalizedUserName = "ADDR@TEST.COM",
            Email = "addr@test.com",
            NormalizedEmail = "ADDR@TEST.COM",
            FirstName = "Addr",
            LastName = "User"
        };
        context.Users.Add(user);
        await context.SaveChangesAsync();

        var addr1 = new Address
        {
            UserId = user.Id,
            FullName = "U1",
            PhoneNumber = "0100000001",
            Country = "EG",
            City = "Cairo",
            Street = "St 1",
            IsDefault = true
        };
        var addr2 = new Address
        {
            UserId = user.Id,
            FullName = "U1",
            PhoneNumber = "0100000001",
            Country = "EG",
            City = "Alex",
            Street = "St 2",
            IsDefault = false
        };
        await addrRepo.AddAsync(addr1);
        await addrRepo.AddAsync(addr2);
        await context.SaveChangesAsync();

        await addrRepo.SetDefaultAsync(user.Id, addr2.Id);

        var defaultAddr = await addrRepo.GetDefaultAddressAsync(user.Id);
        Assert.NotNull(defaultAddr);
        Assert.Equal(addr2.Id, defaultAddr.Id);
    }
}
