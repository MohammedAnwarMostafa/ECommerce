using AutoMapper;
using ECommerce.BLL.DTOs.Cart;
using ECommerce.BLL.DTOs.Category;
using ECommerce.BLL.DTOs.Order;
using ECommerce.BLL.DTOs.Product;
using ECommerce.BLL.Exceptions;
using ECommerce.BLL.Mapping;
using ECommerce.BLL.Services.Implementation;
using ECommerce.DAL.Data;
using ECommerce.DAL.Entities;
using ECommerce.DAL.Enums;
using ECommerce.DAL.Repositories.Abstraction;
using Microsoft.EntityFrameworkCore;
using Moq;

namespace ECommerce.Tests.UnitTests.Services;

public class BllServiceUnitTests
{
    private readonly IMapper _mapper;

    public BllServiceUnitTests()
    {
        var config = new MapperConfiguration(cfg => cfg.AddProfile<MappingProfile>());
        _mapper = config.CreateMapper();
    }

    private static AppDbContext CreateDummyContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlServer("Server=(localdb)\\MSSQLLocalDB;Database=Dummy;Trusted_Connection=True;")
            .Options;
        return new AppDbContext(options);
    }

    [Fact]
    public async Task CategoryService_UpdateWithSelfAsParent_ShouldThrowBusinessRuleException()
    {
        var repoMock = new Mock<ICategoryRepository>();
        repoMock.Setup(r => r.GetByIdAsync(5, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Category { Id = 5, Name = "Clothes", IsActive = true });

        await using var ctx = CreateDummyContext();
        var service = new CategoryService(repoMock.Object, ctx, _mapper);

        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            service.UpdateCategoryAsync(5, new UpdateCategoryDto { Name = "Clothes", ParentCategoryId = 5 }));
    }

    [Fact]
    public async Task ProductService_CreateWithDuplicateSlug_ShouldThrowConflictException()
    {
        var catRepo = new Mock<ICategoryRepository>();
        catRepo.Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Category { Id = 1, Name = "Shoes", IsActive = true });

        var prodRepo = new Mock<IProductRepository>();
        prodRepo.Setup(r => r.ExistsBySlugAsync("nike-air", null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        await using var ctx = CreateDummyContext();
        var service = new ProductService(prodRepo.Object, catRepo.Object, ctx, _mapper);

        await Assert.ThrowsAsync<ConflictException>(() =>
            service.CreateProductAsync(new CreateProductDto { CategoryId = 1, Name = "Nike Air", Slug = "nike-air" }));
    }

    [Fact]
    public async Task CartService_AddItemWithZeroQuantity_ShouldThrowBusinessRuleException()
    {
        var cartRepo = new Mock<ICartRepository>();
        await using var ctx = CreateDummyContext();
        var service = new CartService(cartRepo.Object, ctx);

        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            service.AddItemAsync("user-1", new AddCartItemDto { VariantId = 1, Quantity = 0 }));
    }

    [Fact]
    public async Task OrderService_ConfirmExpiredReservation_ShouldThrowReservationExpiredException()
    {
        var resRepo = new Mock<IReservationRepository>();
        resRepo.Setup(r => r.GetByIdAsync(10, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new InventoryReservation
            {
                Id = 10,
                UserId = "user-1",
                Status = ReservationStatus.Active,
                ExpiresAt = DateTime.UtcNow.AddMinutes(-1)
            });

        await using var ctx = CreateDummyContext();
        var service = new OrderService(
            Mock.Of<IOrderRepository>(),
            resRepo.Object,
            Mock.Of<IInventoryRepository>(),
            Mock.Of<IAddressRepository>(),
            Mock.Of<ICartRepository>(),
            ctx,
            _mapper);

        await Assert.ThrowsAsync<ReservationExpiredException>(() =>
            service.ConfirmOrderAsync("user-1", new ConfirmOrderDto { ReservationId = 10, AddressId = 1 }));
    }

    [Fact]
    public async Task OrderService_CancelDeliveredOrder_ShouldThrowBusinessRuleException()
    {
        var orderRepo = new Mock<IOrderRepository>();
        orderRepo.Setup(r => r.GetWithDetailsAsync(7, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Order
            {
                Id = 7,
                UserId = "user-1",
                Status = OrderStatus.Delivered
            });

        await using var ctx = CreateDummyContext();
        var service = new OrderService(
            orderRepo.Object,
            Mock.Of<IReservationRepository>(),
            Mock.Of<IInventoryRepository>(),
            Mock.Of<IAddressRepository>(),
            Mock.Of<ICartRepository>(),
            ctx,
            _mapper);

        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            service.CancelOrderAsync(7, "user-1", isAdmin: false));
    }

    [Fact]
    public async Task OrderService_InvalidStatusTransition_ShouldThrowBusinessRuleException()
    {
        var orderRepo = new Mock<IOrderRepository>();
        orderRepo.Setup(r => r.GetWithDetailsAsync(8, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Order
            {
                Id = 8,
                UserId = "user-1",
                Status = OrderStatus.Confirmed
            });

        await using var ctx = CreateDummyContext();
        var service = new OrderService(
            orderRepo.Object,
            Mock.Of<IReservationRepository>(),
            Mock.Of<IInventoryRepository>(),
            Mock.Of<IAddressRepository>(),
            Mock.Of<ICartRepository>(),
            ctx,
            _mapper);

        // Confirmed -> Delivered directly is not allowed (must go through Processing -> Shipped -> Delivered)
        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            service.ChangeOrderStatusAsync(8, new UpdateOrderStatusDto { NewStatus = OrderStatus.Delivered }, "admin-1"));
    }
}
