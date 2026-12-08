using ECommerce.BLL;
using ECommerce.BLL.DTOs.Address;
using ECommerce.BLL.DTOs.Auth;
using ECommerce.BLL.DTOs.Cart;
using ECommerce.BLL.DTOs.Category;
using ECommerce.BLL.DTOs.Order;
using ECommerce.BLL.DTOs.Product;
using ECommerce.BLL.Exceptions;
using ECommerce.BLL.Helpers;
using ECommerce.BLL.Services.Abstraction;
using ECommerce.DAL.Data;
using ECommerce.DAL.Entities;
using ECommerce.DAL.Enums;
using ECommerce.DAL.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace ECommerce.Tests.IntegrationTests.Services;

public class BllWorkflowIntegrationTests : IAsyncLifetime
{
    private const string TestConnectionString =
        "Server=(localdb)\\MSSQLLocalDB;Database=ECommerceDb_BllWorkflowTests;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True";

    private ServiceProvider BuildServiceProvider()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.Configure<JwtSettings>(opts =>
        {
            opts.SecretKey = "SuperSecretTestKeyForJwtSigningAtLeast32Chars!";
            opts.Issuer = "ECommerceTest";
            opts.Audience = "ECommerceTest";
            opts.ExpirationMinutes = 60;
        });
        services.AddBusinessLogic(TestConnectionString);
        return services.BuildServiceProvider();
    }

    public async Task InitializeAsync()
    {
        await using var sp = BuildServiceProvider();
        using var scope = sp.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await context.Database.EnsureDeletedAsync();
        await context.Database.MigrateAsync();
        await IdentitySeed.SeedAsync(scope.ServiceProvider);
    }

    public async Task DisposeAsync()
    {
        await using var sp = BuildServiceProvider();
        using var scope = sp.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await context.Database.EnsureDeletedAsync();
    }

    [Fact]
    public async Task FullCheckoutToDeliveryWorkflow_ShouldReserveConfirmDeliverAndDeductStock()
    {
        await using var sp = BuildServiceProvider();
        using var scope = sp.CreateScope();

        var authService = scope.ServiceProvider.GetRequiredService<IAuthService>();
        var categoryService = scope.ServiceProvider.GetRequiredService<ICategoryService>();
        var productService = scope.ServiceProvider.GetRequiredService<IProductService>();
        var variantService = scope.ServiceProvider.GetRequiredService<IProductVariantService>();
        var cartService = scope.ServiceProvider.GetRequiredService<ICartService>();
        var addressService = scope.ServiceProvider.GetRequiredService<IAddressService>();
        var checkoutService = scope.ServiceProvider.GetRequiredService<ICheckoutService>();
        var orderService = scope.ServiceProvider.GetRequiredService<IOrderService>();
        var inventoryService = scope.ServiceProvider.GetRequiredService<IInventoryService>();

        // 1. Register Customer
        var auth = await authService.RegisterCustomerAsync(new RegisterCustomerDto
        {
            FirstName = "Ali",
            LastName = "Hassan",
            Email = "ali@test.com",
            Password = "Password123"
        });
        Assert.False(string.IsNullOrEmpty(auth.Token));
        Assert.Contains(IdentitySeed.CustomerRole, auth.Roles);

        // 2. Create Category, Product, Variant (with InitialStock = 5)
        var cat = await categoryService.CreateCategoryAsync(new CreateCategoryDto { Name = "Apparel" });
        var prod = await productService.CreateProductAsync(new CreateProductDto
        {
            CategoryId = cat.Id,
            Name = "Classic Polo",
            Slug = "classic-polo"
        });
        var variant = await variantService.CreateVariantAsync(new CreateProductVariantDto
        {
            ProductId = prod.Id,
            SKU = "POLO-BLK-M",
            Price = 300m,
            InitialStock = 5
        });
        await productService.ActivateProductAsync(prod.Id);

        // 3. Add to Cart & Create Address
        await cartService.AddItemAsync(auth.UserId, new AddCartItemDto { VariantId = variant.Id, Quantity = 2 });
        var address = await addressService.CreateAddressAsync(auth.UserId, new CreateAddressDto
        {
            FullName = "Ali Hassan",
            PhoneNumber = "01012345678",
            Country = "Egypt",
            City = "Cairo",
            Street = "Tahrir Sq",
            IsDefault = true
        });

        // 4. Checkout (reserves 2 -> OnHand=5, Reserved=2, Available=3)
        var checkout = await checkoutService.CheckoutAsync(auth.UserId, new CheckoutRequestDto { AddressId = address.Id });
        Assert.Equal(600m, checkout.SubTotal);
        Assert.Equal(50m, checkout.ShippingCost);
        Assert.Equal(650m, checkout.TotalAmount);
        Assert.Equal(3, await inventoryService.GetAvailableStockAsync(variant.Id));

        // 5. Confirm Order (COD)
        var order = await orderService.ConfirmOrderAsync(auth.UserId, new ConfirmOrderDto
        {
            ReservationId = checkout.ReservationId,
            AddressId = address.Id
        });
        Assert.Equal(OrderStatus.Confirmed, order.Status);
        Assert.Equal(PaymentStatus.Pending, order.PaymentStatus);

        // 6. Progress Order: Confirmed -> Processing -> Shipped -> Delivered
        await orderService.ChangeOrderStatusAsync(order.Id, new UpdateOrderStatusDto { NewStatus = OrderStatus.Processing }, "admin");
        await orderService.ChangeOrderStatusAsync(order.Id, new UpdateOrderStatusDto { NewStatus = OrderStatus.Shipped }, "admin");
        var delivered = await orderService.ChangeOrderStatusAsync(order.Id, new UpdateOrderStatusDto { NewStatus = OrderStatus.Delivered }, "admin");

        Assert.Equal(OrderStatus.Delivered, delivered.Status);
        Assert.Equal(PaymentStatus.Paid, delivered.PaymentStatus);

        // OnHand should now be 3, Reserved should be 0
        var finalInventory = await inventoryService.GetInventoryAsync(variant.Id);
        Assert.Equal(3, finalInventory.OnHandQuantity);
        Assert.Equal(0, finalInventory.ReservedQuantity);
    }

    [Fact]
    public async Task CancelOrder_ShouldReleaseReservedStock()
    {
        await using var sp = BuildServiceProvider();
        using var scope = sp.CreateScope();

        var authService = scope.ServiceProvider.GetRequiredService<IAuthService>();
        var categoryService = scope.ServiceProvider.GetRequiredService<ICategoryService>();
        var productService = scope.ServiceProvider.GetRequiredService<IProductService>();
        var variantService = scope.ServiceProvider.GetRequiredService<IProductVariantService>();
        var cartService = scope.ServiceProvider.GetRequiredService<ICartService>();
        var addressService = scope.ServiceProvider.GetRequiredService<IAddressService>();
        var checkoutService = scope.ServiceProvider.GetRequiredService<ICheckoutService>();
        var orderService = scope.ServiceProvider.GetRequiredService<IOrderService>();
        var inventoryService = scope.ServiceProvider.GetRequiredService<IInventoryService>();

        var auth = await authService.RegisterCustomerAsync(new RegisterCustomerDto
        {
            FirstName = "Sara",
            LastName = "Adel",
            Email = "sara@test.com",
            Password = "Password123"
        });

        var cat = await categoryService.CreateCategoryAsync(new CreateCategoryDto { Name = "Accessories" });
        var prod = await productService.CreateProductAsync(new CreateProductDto
        {
            CategoryId = cat.Id,
            Name = "Leather Belt",
            Slug = "leather-belt"
        });
        var variant = await variantService.CreateVariantAsync(new CreateProductVariantDto
        {
            ProductId = prod.Id,
            SKU = "BELT-01",
            Price = 200m,
            InitialStock = 4
        });
        await productService.ActivateProductAsync(prod.Id);

        await cartService.AddItemAsync(auth.UserId, new AddCartItemDto { VariantId = variant.Id, Quantity = 2 });
        var address = await addressService.CreateAddressAsync(auth.UserId, new CreateAddressDto
        {
            FullName = "Sara Adel",
            PhoneNumber = "01099999999",
            Country = "Egypt",
            City = "Alex",
            Street = "Corniche",
            IsDefault = true
        });

        var checkout = await checkoutService.CheckoutAsync(auth.UserId, new CheckoutRequestDto { AddressId = address.Id });
        var order = await orderService.ConfirmOrderAsync(auth.UserId, new ConfirmOrderDto
        {
            ReservationId = checkout.ReservationId,
            AddressId = address.Id
        });

        Assert.Equal(2, await inventoryService.GetAvailableStockAsync(variant.Id));

        var cancelled = await orderService.CancelOrderAsync(order.Id, auth.UserId, isAdmin: false, "Changed my mind");
        Assert.Equal(OrderStatus.Cancelled, cancelled.Status);
        Assert.Equal(4, await inventoryService.GetAvailableStockAsync(variant.Id));
    }

    [Fact]
    public async Task ExpireReservations_ShouldReleaseExpiredStockIdempotently()
    {
        await using var sp = BuildServiceProvider();
        using var scope = sp.CreateScope();

        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var authService = scope.ServiceProvider.GetRequiredService<IAuthService>();
        var categoryService = scope.ServiceProvider.GetRequiredService<ICategoryService>();
        var productService = scope.ServiceProvider.GetRequiredService<IProductService>();
        var variantService = scope.ServiceProvider.GetRequiredService<IProductVariantService>();
        var reservationService = scope.ServiceProvider.GetRequiredService<IReservationService>();
        var inventoryService = scope.ServiceProvider.GetRequiredService<IInventoryService>();

        var auth = await authService.RegisterCustomerAsync(new RegisterCustomerDto
        {
            FirstName = "Omar",
            LastName = "Zaki",
            Email = "omar@test.com",
            Password = "Password123"
        });

        var cat = await categoryService.CreateCategoryAsync(new CreateCategoryDto { Name = "Hats" });
        var prod = await productService.CreateProductAsync(new CreateCategoryDto().Name == "" ? new CreateProductDto
        {
            CategoryId = cat.Id,
            Name = "Cap",
            Slug = "cap-hat"
        } : null!);
        var variant = await variantService.CreateVariantAsync(new CreateProductVariantDto
        {
            ProductId = prod.Id,
            SKU = "CAP-01",
            Price = 100m,
            InitialStock = 3
        });
        await productService.ActivateProductAsync(prod.Id);

        var res = await reservationService.CreateReservationAsync(auth.UserId,
            [new() { VariantId = variant.Id, Quantity = 2 }]);

        Assert.Equal(1, await inventoryService.GetAvailableStockAsync(variant.Id));

        // Force expiration timestamp in the past
        await context.InventoryReservations
            .Where(r => r.Id == res.Id)
            .ExecuteUpdateAsync(s => s.SetProperty(r => r.ExpiresAt, DateTime.UtcNow.AddMinutes(-1)));

        var expiredCount = await reservationService.ExpireReservationsAsync();
        Assert.Equal(1, expiredCount);
        Assert.Equal(3, await inventoryService.GetAvailableStockAsync(variant.Id));

        // Running again should be a no-op
        var secondRun = await reservationService.ExpireReservationsAsync();
        Assert.Equal(0, secondRun);
    }
}
