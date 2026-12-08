using ECommerce.BLL.DTOs.Order;

namespace ECommerce.BLL.Services.Abstraction;

public interface ICheckoutService
{
    Task<CheckoutResponseDto> CheckoutAsync(string userId, CheckoutRequestDto dto, CancellationToken cancellationToken = default);
}
