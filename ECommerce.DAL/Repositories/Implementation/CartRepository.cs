using ECommerce.DAL.Data;
using ECommerce.DAL.Entities;
using ECommerce.DAL.Repositories.Abstraction;
using Microsoft.EntityFrameworkCore;

namespace ECommerce.DAL.Repositories.Implementation;

public class CartRepository : ICartRepository
{
    private readonly AppDbContext _context;

    public CartRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<Cart?> GetByUserIdAsync(string userId, CancellationToken cancellationToken = default)
    {
        return await _context.Carts
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.UserId == userId, cancellationToken);
    }

    public async Task<Cart?> GetWithItemsAsync(string userId, CancellationToken cancellationToken = default)
    {
        return await _context.Carts
            .AsNoTracking()
            .Include(c => c.Items)
                .ThenInclude(i => i.Variant)
                    .ThenInclude(v => v.Product)
            .Include(c => c.Items)
                .ThenInclude(i => i.Variant)
                    .ThenInclude(v => v.Inventory)
            .FirstOrDefaultAsync(c => c.UserId == userId, cancellationToken);
    }

    public async Task AddAsync(Cart cart, CancellationToken cancellationToken = default)
    {
        await _context.Carts.AddAsync(cart, cancellationToken);
    }

    public async Task AddItemAsync(CartItem item, CancellationToken cancellationToken = default)
    {
        await _context.CartItems.AddAsync(item, cancellationToken);
    }

    public async Task UpdateItemQuantityAsync(long cartId, int variantId, int quantity, CancellationToken cancellationToken = default)
    {
        await _context.CartItems
            .Where(ci => ci.CartId == cartId && ci.VariantId == variantId)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(ci => ci.Quantity, quantity)
                .SetProperty(ci => ci.UpdatedAt, DateTime.UtcNow),
                cancellationToken);
    }

    public async Task RemoveItemAsync(long cartId, int variantId, CancellationToken cancellationToken = default)
    {
        await _context.CartItems
            .Where(ci => ci.CartId == cartId && ci.VariantId == variantId)
            .ExecuteDeleteAsync(cancellationToken);
    }

    public async Task ClearAsync(long cartId, CancellationToken cancellationToken = default)
    {
        await _context.CartItems
            .Where(ci => ci.CartId == cartId)
            .ExecuteDeleteAsync(cancellationToken);
    }
}
