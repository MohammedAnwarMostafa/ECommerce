using ECommerce.BLL.DTOs.Cart;

namespace ECommerce.BLL.Services.Abstraction;

public interface ICartService
{
    Task<CartDto> GetMyCartAsync(string userId, CancellationToken cancellationToken = default);
    Task<CartDto> AddItemAsync(string userId, AddCartItemDto dto, CancellationToken cancellationToken = default);
    Task<CartDto> UpdateQuantityAsync(string userId, int variantId, UpdateCartItemDto dto, CancellationToken cancellationToken = default);
    Task<CartDto> RemoveItemAsync(string userId, int variantId, CancellationToken cancellationToken = default);
    Task ClearCartAsync(string userId, CancellationToken cancellationToken = default);
}
