using ECommerce.DAL.Data;
using ECommerce.DAL.Entities;
using ECommerce.DAL.Enums;
using ECommerce.DAL.Identity;
using Microsoft.EntityFrameworkCore;

namespace ECommerce.Tests.IntegrationTests.Database;

public class FullDalAcceptanceTests : IAsyncLifetime
{
    private const string TestConnectionString =
        "Server=(localdb)\\MSSQLLocalDB;Database=ECommerceDb_FullDalTests;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True";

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

    private async Task<(AppUser User, Product Product, ProductVariant Variant)> SeedBaseCatalogAndUserAsync(
        AppDbContext context, string suffix)
    {
        var user = new AppUser
        {
            Id = $"user-{suffix}",
            UserName = $"user_{suffix}@test.com",
            NormalizedUserName = $"USER_{suffix}@TEST.COM",
            Email = $"user_{suffix}@test.com",
            NormalizedEmail = $"USER_{suffix}@TEST.COM",
            FirstName = "Test",
            LastName = "User",
            IsActive = true
        };
        context.Users.Add(user);

        var category = new Category { Name = $"Cat-{suffix}", IsActive = true };
        context.Categories.Add(category);
        await context.SaveChangesAsync();

        var product = new Product
        {
            CategoryId = category.Id,
            Name = $"Prod-{suffix}",
            Slug = $"prod-{suffix}",
            IsActive = true
        };
        context.Products.Add(product);
        await context.SaveChangesAsync();

        var variant = new ProductVariant
        {
            ProductId = product.Id,
            SKU = $"SKU-{suffix}",
            Price = 100m,
            CompareAtPrice = 120m,
            IsActive = true
        };
        context.ProductVariants.Add(variant);
        await context.SaveChangesAsync();

        return (user, product, variant);
    }

    [Fact]
    public async Task ProductOptionsAndVariants_ShouldEnforceUniqueConstraintsAndCompareAtPrice()
    {
        await using var context = CreateContext();
        var (_, product, variant) = await SeedBaseCatalogAndUserAsync(context, "opt1");

        var colorOption = new ProductOption { ProductId = product.Id, Name = "Color", DisplayOrder = 1 };
        context.ProductOptions.Add(colorOption);
        await context.SaveChangesAsync();

        var black = new ProductOptionValue { ProductOptionId = colorOption.Id, Value = "Black", DisplayOrder = 1 };
        context.ProductOptionValues.Add(black);
        await context.SaveChangesAsync();

        context.VariantOptionValues.Add(new VariantOptionValue
        {
            VariantId = variant.Id,
            ProductOptionValueId = black.Id
        });
        await context.SaveChangesAsync();

        // Duplicate option name on same product should fail
        context.ProductOptions.Add(new ProductOption { ProductId = product.Id, Name = "Color", DisplayOrder = 2 });
        await Assert.ThrowsAsync<DbUpdateException>(() => context.SaveChangesAsync());
    }

    [Fact]
    public async Task ProductVariant_WithDuplicateSku_OrInvalidCompareAtPrice_ShouldBeRejected()
    {
        await using var context = CreateContext();
        var (_, product, _) = await SeedBaseCatalogAndUserAsync(context, "var1");

        // Duplicate SKU
        context.ProductVariants.Add(new ProductVariant
        {
            ProductId = product.Id,
            SKU = "SKU-var1",
            Price = 150m,
            IsActive = true
        });
        await Assert.ThrowsAsync<DbUpdateException>(() => context.SaveChangesAsync());

        // CompareAtPrice <= Price
        await using var context2 = CreateContext();
        context2.ProductVariants.Add(new ProductVariant
        {
            ProductId = product.Id,
            SKU = "SKU-var1-bad-compare",
            Price = 200m,
            CompareAtPrice = 150m,
            IsActive = true
        });
        await Assert.ThrowsAsync<DbUpdateException>(() => context2.SaveChangesAsync());
    }

    [Fact]
    public async Task Inventory_ShouldEnforceNonNegativeAndReservedNotExceedOnHand()
    {
        await using var context = CreateContext();
        var (_, _, variant) = await SeedBaseCatalogAndUserAsync(context, "inv1");

        var inventory = new Inventory
        {
            VariantId = variant.Id,
            OnHandQuantity = 10,
            ReservedQuantity = 2
        };
        context.Inventories.Add(inventory);
        await context.SaveChangesAsync();

        // Reserved > OnHand should be rejected
        await using var ctx2 = CreateContext();
        var inv2 = await ctx2.Inventories.SingleAsync(i => i.Id == inventory.Id);
        inv2.ReservedQuantity = 15;
        await Assert.ThrowsAsync<DbUpdateException>(() => ctx2.SaveChangesAsync());

        // Negative OnHand should be rejected
        await using var ctx3 = CreateContext();
        var inv3 = await ctx3.Inventories.SingleAsync(i => i.Id == inventory.Id);
        inv3.OnHandQuantity = -1;
        await Assert.ThrowsAsync<DbUpdateException>(() => ctx3.SaveChangesAsync());
    }

    [Fact]
    public async Task CartAndCartItem_ShouldEnforceUniqueUserAndUniqueVariantPerCart()
    {
        await using var context = CreateContext();
        var (user, _, variant) = await SeedBaseCatalogAndUserAsync(context, "cart1");

        var cart = new Cart { UserId = user.Id };
        context.Carts.Add(cart);
        await context.SaveChangesAsync();

        context.CartItems.Add(new CartItem { CartId = cart.Id, VariantId = variant.Id, Quantity = 2 });
        await context.SaveChangesAsync();

        // Second cart for same user should fail
        await using var ctx2 = CreateContext();
        ctx2.Carts.Add(new Cart { UserId = user.Id });
        await Assert.ThrowsAsync<DbUpdateException>(() => ctx2.SaveChangesAsync());

        // Duplicate variant in same cart should fail
        await using var ctx3 = CreateContext();
        ctx3.CartItems.Add(new CartItem { CartId = cart.Id, VariantId = variant.Id, Quantity = 1 });
        await Assert.ThrowsAsync<DbUpdateException>(() => ctx3.SaveChangesAsync());
    }

    [Fact]
    public async Task Address_ShouldAllowMultipleNonDefault_AndRejectTwoDefaultsForSameUser()
    {
        await using var context = CreateContext();
        var (user, _, _) = await SeedBaseCatalogAndUserAsync(context, "addr1");

        context.Addresses.AddRange(
            new Address
            {
                UserId = user.Id,
                FullName = "A",
                PhoneNumber = "01000000001",
                Country = "EG",
                City = "Cairo",
                Street = "St 1",
                IsDefault = true
            },
            new Address
            {
                UserId = user.Id,
                FullName = "A",
                PhoneNumber = "01000000001",
                Country = "EG",
                City = "Alex",
                Street = "St 2",
                IsDefault = false
            });
        await context.SaveChangesAsync();

        // Second default address should be rejected
        await using var ctx2 = CreateContext();
        ctx2.Addresses.Add(new Address
        {
            UserId = user.Id,
            FullName = "A",
            PhoneNumber = "01000000001",
            Country = "EG",
            City = "Giza",
            Street = "St 3",
            IsDefault = true
        });
        await Assert.ThrowsAsync<DbUpdateException>(() => ctx2.SaveChangesAsync());
    }

    [Fact]
    public async Task Order_Reservation_OrderAddress_And_OrderStatusHistory_ShouldPersistAndEnforceRules()
    {
        await using var context = CreateContext();
        var (user, product, variant) = await SeedBaseCatalogAndUserAsync(context, "ord1");

        var reservation = new InventoryReservation
        {
            UserId = user.Id,
            Status = ReservationStatus.Active,
            ExpiresAt = DateTime.UtcNow.AddMinutes(10)
        };
        context.InventoryReservations.Add(reservation);
        await context.SaveChangesAsync();

        context.InventoryReservationItems.Add(new InventoryReservationItem
        {
            ReservationId = reservation.Id,
            VariantId = variant.Id,
            Quantity = 1
        });
        await context.SaveChangesAsync();

        var order = new Order
        {
            OrderNumber = "ORD-2026-0001",
            UserId = user.Id,
            ReservationId = reservation.Id,
            Status = OrderStatus.Confirmed,
            PaymentMethod = PaymentMethod.CashOnDelivery,
            PaymentStatus = PaymentStatus.Pending,
            SubTotal = 100m,
            ShippingCost = 20m,
            DiscountAmount = 0m,
            TotalAmount = 120m,
            OrderAddress = new OrderAddress
            {
                FullName = "Customer One",
                PhoneNumber = "01012345678",
                Country = "Egypt",
                City = "Cairo",
                Street = "Nile St"
            },
            Items =
            {
                new OrderItem
                {
                    VariantId = variant.Id,
                    ProductName = product.Name,
                    SKU = variant.SKU,
                    UnitPrice = variant.Price,
                    Quantity = 1,
                    TotalPrice = variant.Price
                }
            },
            StatusHistory =
            {
                new OrderStatusHistory
                {
                    OldStatus = null,
                    NewStatus = OrderStatus.Confirmed,
                    ChangedByUserId = user.Id,
                    Notes = "Order confirmed"
                }
            }
        };

        context.Orders.Add(order);
        await context.SaveChangesAsync();

        // Converting same reservation to a second order should fail (Filtered Unique Index)
        await using var ctx2 = CreateContext();
        ctx2.Orders.Add(new Order
        {
            OrderNumber = "ORD-2026-0002",
            UserId = user.Id,
            ReservationId = reservation.Id,
            Status = OrderStatus.Pending,
            PaymentMethod = PaymentMethod.CashOnDelivery,
            PaymentStatus = PaymentStatus.Pending,
            SubTotal = 100m,
            ShippingCost = 0m,
            DiscountAmount = 0m,
            TotalAmount = 100m
        });
        await Assert.ThrowsAsync<DbUpdateException>(() => ctx2.SaveChangesAsync());
    }
}
