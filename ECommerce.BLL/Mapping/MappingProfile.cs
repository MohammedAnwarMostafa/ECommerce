using AutoMapper;
using ECommerce.BLL.DTOs.Address;
using ECommerce.BLL.DTOs.Auth;
using ECommerce.BLL.DTOs.Category;
using ECommerce.BLL.DTOs.Inventory;
using ECommerce.BLL.DTOs.Order;
using ECommerce.BLL.DTOs.Product;
using ECommerce.BLL.DTOs.Reservation;
using ECommerce.DAL.Entities;
using ECommerce.DAL.Identity;

namespace ECommerce.BLL.Mapping;

public class MappingProfile : Profile
{
    public MappingProfile()
    {
        // Auth
        CreateMap<AppUser, UserProfileDto>();

        // Category
        CreateMap<CreateCategoryDto, Category>();
        CreateMap<Category, CategoryDto>();
        CreateMap<Category, CategoryTreeDto>();

        // Product
        CreateMap<CreateProductDto, Product>();
        CreateMap<ProductImage, ProductImageDto>();
        CreateMap<ProductOptionValue, ProductOptionValueDto>();
        CreateMap<ProductOption, ProductOptionDto>();
        CreateMap<Product, ProductListDto>()
            .ForMember(d => d.PrimaryImageUrl,
                opt => opt.MapFrom(s => s.Images.FirstOrDefault(i => i.IsPrimary) != null
                    ? s.Images.First(i => i.IsPrimary).ImageUrl
                    : null))
            .ForMember(d => d.MinPrice,
                opt => opt.MapFrom(s => s.Variants.Any(v => v.IsActive)
                    ? s.Variants.Where(v => v.IsActive).Min(v => v.Price)
                    : (decimal?)null));
        CreateMap<Product, ProductDetailsDto>()
            .ForMember(d => d.CategoryName, opt => opt.MapFrom(s => s.Category != null ? s.Category.Name : string.Empty));

        CreateMap<ProductVariant, ProductVariantDto>()
            .ForMember(d => d.AvailableStock,
                opt => opt.MapFrom(s => s.Inventory != null
                    ? s.Inventory.OnHandQuantity - s.Inventory.ReservedQuantity
                    : 0))
            .ForMember(d => d.Options,
                opt => opt.MapFrom(s => s.VariantOptionValues.ToDictionary(
                    v => v.ProductOptionValue.ProductOption.Name,
                    v => v.ProductOptionValue.Value)));

        // Inventory
        CreateMap<Inventory, InventoryDto>();
        CreateMap<InventoryTransaction, InventoryTransactionDto>();

        // Reservation
        CreateMap<InventoryReservationItem, ReservationItemDto>();
        CreateMap<InventoryReservation, ReservationDto>();

        // Address & OrderAddress Snapshot
        CreateMap<CreateAddressDto, Address>();
        CreateMap<Address, AddressDto>();
        CreateMap<Address, OrderAddress>()
            .ForMember(d => d.Id, opt => opt.Ignore())
            .ForMember(d => d.OrderId, opt => opt.Ignore())
            .ForMember(d => d.Order, opt => opt.Ignore());
        CreateMap<OrderAddress, OrderAddressDto>();

        // Order
        CreateMap<OrderItem, OrderItemDto>();
        CreateMap<OrderStatusHistory, OrderStatusHistoryDto>();
        CreateMap<Order, OrderDto>();
        CreateMap<Order, OrderDetailsDto>()
            .ForMember(d => d.Address, opt => opt.MapFrom(s => s.OrderAddress));
    }
}
