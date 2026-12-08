using ECommerce.DAL.Entities;

namespace ECommerce.DAL.Repositories.Abstraction;

public interface ICartRepository
{
    Task<Cart?> GetByUserIdAsync(string userId, CancellationToken cancellationToken = default);
    Task<Cart?> GetWithItemsAsync(string userId, CancellationToken cancellationToken = default);
    Task AddAsync(Cart cart, CancellationToken cancellationToken = default);
    Task AddItemAsync(CartItem item, CancellationToken cancellationToken = default);
    Task UpdateItemQuantityAsync(long cartId, int variantId, int quantity, CancellationToken cancellationToken = default);
    Task RemoveItemAsync(long cartId, int variantId, CancellationToken cancellationToken = default);
    Task ClearAsync(long cartId, CancellationToken cancellationToken = default);
}
