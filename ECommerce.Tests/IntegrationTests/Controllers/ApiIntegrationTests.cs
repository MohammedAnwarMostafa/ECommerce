using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using ECommerce.BLL.DTOs.Address;
using ECommerce.BLL.DTOs.Auth;
using ECommerce.BLL.DTOs.Cart;
using ECommerce.BLL.DTOs.Category;
using ECommerce.BLL.DTOs.Inventory;
using ECommerce.BLL.DTOs.Order;
using ECommerce.BLL.DTOs.Product;
using ECommerce.DAL.Data;
using ECommerce.DAL.Enums;
using ECommerce.DAL.Identity;
using ECommerce.PL.Configuration;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ECommerce.Tests.IntegrationTests.Controllers;

public class CustomWebApplicationFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private const string TestConnectionString =
        "Server=(localdb)\\MSSQLLocalDB;Database=ECommerceDb_ApiIntegrationTests;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.ConfigureAppConfiguration((_, config) =>
        {
            config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:DefaultConnection"] = TestConnectionString,
                ["JwtSettings:SecretKey"] = "IntegrationTest_SuperSecretSigningKey_32Chars!",
                ["JwtSettings:Issuer"] = "ECommerceTest",
                ["JwtSettings:Audience"] = "ECommerceTest",
                ["JwtSettings:ExpirationMinutes"] = "60",
                ["AdminSeed:Email"] = "admin@test.local",
                ["AdminSeed:Password"] = "Admin1234"
            });
        });
    }

    public async Task InitializeAsync()
    {
        using var scope = Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await context.Database.EnsureDeletedAsync();
        await context.Database.MigrateAsync();
        await IdentitySeed.SeedAsync(scope.ServiceProvider, "admin@test.local", "Admin1234");
    }

    public new async Task DisposeAsync()
    {
        using var scope = Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await context.Database.EnsureDeletedAsync();
        await base.DisposeAsync();
    }
}

public class ApiIntegrationTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;

    public ApiIntegrationTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
    }

    private async Task<string> LoginAsync(HttpClient client, string email, string password)
    {
        var response = await client.PostAsJsonAsync("/api/v1/auth/login", new LoginDto
        {
            Email = email,
            Password = password
        });
        response.EnsureSuccessStatusCode();
        var payload = await response.Content.ReadFromJsonAsync<ApiResponse<AuthResponseDto>>();
        return payload!.Data!.Token;
    }

    private async Task<string> RegisterCustomerAsync(HttpClient client, string email)
    {
        var response = await client.PostAsJsonAsync("/api/v1/auth/register", new RegisterCustomerDto
        {
            FirstName = "Test",
            LastName = "Customer",
            Email = email,
            Password = "Password123"
        });
        response.EnsureSuccessStatusCode();
        var payload = await response.Content.ReadFromJsonAsync<ApiResponse<AuthResponseDto>>();
        return payload!.Data!.Token;
    }

    [Fact]
    public async Task Login_WithInvalidCredentials_ShouldReturn400()
    {
        var client = _factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/v1/auth/login", new LoginDto
        {
            Email = "nonexistent@test.local",
            Password = "WrongPassword123"
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task PublicProductsEndpoint_ShouldReturn200()
    {
        var client = _factory.CreateClient();
        var response = await client.GetAsync("/api/v1/products");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Customer_AccessingAdminEndpoints_ShouldReturn403Forbidden()
    {
        var client = _factory.CreateClient();
        var customerToken = await RegisterCustomerAsync(client, "cust_forbidden@test.local");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", customerToken);

        var catResp = await client.PostAsJsonAsync("/api/v1/categories", new CreateCategoryDto { Name = "Hack" });
        Assert.Equal(HttpStatusCode.Forbidden, catResp.StatusCode);

        var invResp = await client.PostAsJsonAsync("/api/v1/admin/inventory/stock-in", new AddStockDto { VariantId = 1, Quantity = 10 });
        Assert.Equal(HttpStatusCode.Forbidden, invResp.StatusCode);
    }

    [Fact]
    public async Task EndToEnd_AdminCreatesCatalog_CustomerChecksOutAndOrders_OtherCustomerCannotAccessOrder()
    {
        var adminClient = _factory.CreateClient();
        var adminToken = await LoginAsync(adminClient, "admin@test.local", "Admin1234");
        adminClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);

        // 1. Admin creates Category, Product, Variant (stock = 2), activates Product
        var catResp = await adminClient.PostAsJsonAsync("/api/v1/categories", new CreateCategoryDto { Name = "API Shoes" });
        catResp.EnsureSuccessStatusCode();
        var category = (await catResp.Content.ReadFromJsonAsync<ApiResponse<CategoryDto>>())!.Data!;

        var prodResp = await adminClient.PostAsJsonAsync("/api/v1/admin/products", new CreateProductDto
        {
            CategoryId = category.Id,
            Name = "API Sneaker",
            Slug = "api-sneaker"
        });
        prodResp.EnsureSuccessStatusCode();
        var product = (await prodResp.Content.ReadFromJsonAsync<ApiResponse<ProductDetailsDto>>())!.Data!;

        var varResp = await adminClient.PostAsJsonAsync($"/api/v1/admin/products/{product.Id}/variants", new CreateProductVariantDto
        {
            ProductId = product.Id,
            SKU = "API-SNK-01",
            Price = 400m,
            InitialStock = 2
        });
        varResp.EnsureSuccessStatusCode();
        var variant = (await varResp.Content.ReadFromJsonAsync<ApiResponse<ProductVariantDto>>())!.Data!;

        var activateResp = await adminClient.PatchAsync($"/api/v1/admin/products/{product.Id}/activate", null);
        activateResp.EnsureSuccessStatusCode();

        // 2. Customer 1 registers, adds 2 items to cart, creates address, checks out, confirms order
        var cust1Client = _factory.CreateClient();
        var cust1Token = await RegisterCustomerAsync(cust1Client, "cust1_e2e@test.local");
        cust1Client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", cust1Token);

        var cartResp = await cust1Client.PostAsJsonAsync("/api/v1/cart/items", new AddCartItemDto
        {
            VariantId = variant.Id,
            Quantity = 2
        });
        cartResp.EnsureSuccessStatusCode();

        var addrResp = await cust1Client.PostAsJsonAsync("/api/v1/addresses", new CreateAddressDto
        {
            FullName = "Customer One",
            PhoneNumber = "01000000001",
            Country = "Egypt",
            City = "Cairo",
            Street = "Main St",
            IsDefault = true
        });
        addrResp.EnsureSuccessStatusCode();
        var address = (await addrResp.Content.ReadFromJsonAsync<ApiResponse<AddressDto>>())!.Data!;

        var checkoutResp = await cust1Client.PostAsJsonAsync("/api/v1/checkout", new CheckoutRequestDto
        {
            AddressId = address.Id
        });
        checkoutResp.EnsureSuccessStatusCode();
        var checkout = (await checkoutResp.Content.ReadFromJsonAsync<ApiResponse<CheckoutResponseDto>>())!.Data!;

        var orderResp = await cust1Client.PostAsJsonAsync("/api/v1/orders", new ConfirmOrderDto
        {
            ReservationId = checkout.ReservationId,
            AddressId = address.Id
        });
        Assert.Equal(HttpStatusCode.Created, orderResp.StatusCode);
        var order = (await orderResp.Content.ReadFromJsonAsync<ApiResponse<OrderDetailsDto>>())!.Data!;
        Assert.Equal(OrderStatus.Confirmed, order.Status);

        // 3. Customer 2 tries to view Customer 1's order -> 403 Forbidden
        var cust2Client = _factory.CreateClient();
        var cust2Token = await RegisterCustomerAsync(cust2Client, "cust2_e2e@test.local");
        cust2Client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", cust2Token);

        var forbiddenOrderResp = await cust2Client.GetAsync($"/api/v1/orders/{order.Id}");
        Assert.Equal(HttpStatusCode.Forbidden, forbiddenOrderResp.StatusCode);

        // 4. Customer 2 tries to checkout out-of-stock item -> 409 Conflict
        await cust2Client.PostAsJsonAsync("/api/v1/cart/items", new AddCartItemDto { VariantId = variant.Id, Quantity = 1 });
        var addr2Resp = await cust2Client.PostAsJsonAsync("/api/v1/addresses", new CreateAddressDto
        {
            FullName = "Customer Two",
            PhoneNumber = "01000000002",
            Country = "Egypt",
            City = "Giza",
            Street = "Pyramids Rd",
            IsDefault = true
        });
        var addr2 = (await addr2Resp.Content.ReadFromJsonAsync<ApiResponse<AddressDto>>())!.Data!;
        var outOfStockResp = await cust2Client.PostAsJsonAsync("/api/v1/checkout", new CheckoutRequestDto { AddressId = addr2.Id });
        Assert.Equal(HttpStatusCode.Conflict, outOfStockResp.StatusCode);

        // 5. Admin updates order status -> Processing -> Shipped -> Delivered
        var procResp = await adminClient.PatchAsJsonAsync($"/api/v1/admin/orders/{order.Id}/status",
            new UpdateOrderStatusDto { NewStatus = OrderStatus.Processing });
        procResp.EnsureSuccessStatusCode();
        var procOrder = (await procResp.Content.ReadFromJsonAsync<ApiResponse<OrderDetailsDto>>())!.Data!;
        Assert.Equal(OrderStatus.Processing, procOrder.Status);
    }
}
