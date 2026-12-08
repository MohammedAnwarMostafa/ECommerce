using ECommerce.BLL.DTOs.Order;
using ECommerce.BLL.DTOs.Reservation;
using ECommerce.BLL.Exceptions;
using ECommerce.BLL.Services.Abstraction;
using ECommerce.DAL.Repositories.Abstraction;

namespace ECommerce.BLL.Services.Implementation;

public class CheckoutService : ICheckoutService
{
    private const decimal FreeShippingThreshold = 1000m;
    private const decimal StandardShippingCost = 50m;

    private readonly ICartRepository _cartRepository;
    private readonly IAddressRepository _addressRepository;
    private readonly IReservationService _reservationService;

    public CheckoutService(
        ICartRepository cartRepository,
        IAddressRepository addressRepository,
        IReservationService reservationService)
    {
        _cartRepository = cartRepository;
        _addressRepository = addressRepository;
        _reservationService = reservationService;
    }

    public async Task<CheckoutResponseDto> CheckoutAsync(string userId, CheckoutRequestDto dto, CancellationToken cancellationToken = default)
    {
        var address = await _addressRepository.GetByIdAsync(dto.AddressId, cancellationToken)
            ?? throw new NotFoundException($"Address {dto.AddressId} was not found.");

        if (address.UserId != userId)
        {
            throw new UnauthorizedResourceException("You cannot checkout with an address belonging to another user.");
        }

        var cart = await _cartRepository.GetWithItemsAsync(userId, cancellationToken)
            ?? throw new BusinessRuleException("Your shopping cart is empty.");

        if (cart.Items.Count == 0)
        {
            throw new BusinessRuleException("Your shopping cart is empty.");
        }

        var checkoutItems = new List<CheckoutItemDto>();
        var reservationItems = new List<ReservationItemDto>();

        foreach (var cartItem in cart.Items)
        {
            if (!cartItem.Variant.IsActive || !cartItem.Variant.Product.IsActive)
            {
                throw new BusinessRuleException($"Product '{cartItem.Variant.Product.Name}' ({cartItem.Variant.SKU}) is no longer available.");
            }

            checkoutItems.Add(new CheckoutItemDto
            {
                VariantId = cartItem.VariantId,
                ProductName = cartItem.Variant.Product.Name,
                SKU = cartItem.Variant.SKU,
                UnitPrice = cartItem.Variant.Price,
                Quantity = cartItem.Quantity
            });

            reservationItems.Add(new ReservationItemDto
            {
                VariantId = cartItem.VariantId,
                Quantity = cartItem.Quantity
            });
        }

        var reservation = await _reservationService.CreateReservationAsync(userId, reservationItems, cancellationToken);

        var subTotal = checkoutItems.Sum(i => i.TotalPrice);
        var shippingCost = subTotal >= FreeShippingThreshold ? 0m : StandardShippingCost;
        var discountAmount = 0m;

        return new CheckoutResponseDto
        {
            ReservationId = reservation.Id,
            ExpiresAt = reservation.ExpiresAt ?? DateTime.UtcNow.AddMinutes(10),
            Items = checkoutItems,
            SubTotal = subTotal,
            ShippingCost = shippingCost,
            DiscountAmount = discountAmount,
            TotalAmount = subTotal + shippingCost - discountAmount
        };
    }
}
