using ECommerce.BLL.DTOs.Cart;
using ECommerce.BLL.Exceptions;
using ECommerce.BLL.Services.Abstraction;
using ECommerce.DAL.Data;
using ECommerce.DAL.Entities;
using ECommerce.DAL.Repositories.Abstraction;
using Microsoft.EntityFrameworkCore;

namespace ECommerce.BLL.Services.Implementation;

public class CartService : ICartService
{
    private readonly ICartRepository _cartRepository;
    private readonly AppDbContext _context;

    public CartService(ICartRepository cartRepository, AppDbContext context)
    {
        _cartRepository = cartRepository;
        _context = context;
    }

    public async Task<CartDto> GetMyCartAsync(string userId, CancellationToken cancellationToken = default)
    {
        var cart = await _cartRepository.GetWithItemsAsync(userId, cancellationToken);
        if (cart is null)
        {
            return new CartDto { UserId = userId };
        }

        return MapCartDto(cart);
    }

    public async Task<CartDto> AddItemAsync(string userId, AddCartItemDto dto, CancellationToken cancellationToken = default)
    {
        if (dto.Quantity <= 0)
        {
            throw new BusinessRuleException("Quantity must be greater than zero.");
        }

        var variant = await _context.ProductVariants
            .AsNoTracking()
            .Include(v => v.Product)
            .FirstOrDefaultAsync(v => v.Id == dto.VariantId, cancellationToken)
            ?? throw new NotFoundException($"Product variant {dto.VariantId} was not found.");

        if (!variant.IsActive || !variant.Product.IsActive)
        {
            throw new BusinessRuleException("Cannot add an inactive product or variant to the cart.");
        }

        var cart = await _cartRepository.GetWithItemsAsync(userId, cancellationToken);
        if (cart is null)
        {
            cart = new Cart
            {
                UserId = userId,
                CreatedAt = DateTime.UtcNow
            };
            await _cartRepository.AddAsync(cart, cancellationToken);
            await _context.SaveChangesAsync(cancellationToken);
        }

        var existingItem = cart.Items.FirstOrDefault(i => i.VariantId == dto.VariantId);
        if (existingItem is not null)
        {
            await _cartRepository.UpdateItemQuantityAsync(
                cart.Id,
                dto.VariantId,
                existingItem.Quantity + dto.Quantity,
                cancellationToken);
        }
        else
        {
            await _cartRepository.AddItemAsync(new CartItem
            {
                CartId = cart.Id,
                VariantId = dto.VariantId,
                Quantity = dto.Quantity,
                AddedAt = DateTime.UtcNow
            }, cancellationToken);
            await _context.SaveChangesAsync(cancellationToken);
        }

        return await GetMyCartAsync(userId, cancellationToken);
    }

    public async Task<CartDto> UpdateQuantityAsync(string userId, int variantId, UpdateCartItemDto dto, CancellationToken cancellationToken = default)
    {
        if (dto.Quantity <= 0)
        {
            throw new BusinessRuleException("Quantity must be greater than zero.");
        }

        var cart = await _cartRepository.GetWithItemsAsync(userId, cancellationToken)
            ?? throw new NotFoundException("Shopping cart was not found.");

        if (cart.Items.All(i => i.VariantId != variantId))
        {
            throw new NotFoundException($"Variant {variantId} is not in the cart.");
        }

        await _cartRepository.UpdateItemQuantityAsync(cart.Id, variantId, dto.Quantity, cancellationToken);

        return await GetMyCartAsync(userId, cancellationToken);
    }

    public async Task<CartDto> RemoveItemAsync(string userId, int variantId, CancellationToken cancellationToken = default)
    {
        var cart = await _cartRepository.GetWithItemsAsync(userId, cancellationToken)
            ?? throw new NotFoundException("Shopping cart was not found.");

        await _cartRepository.RemoveItemAsync(cart.Id, variantId, cancellationToken);

        return await GetMyCartAsync(userId, cancellationToken);
    }

    public async Task ClearCartAsync(string userId, CancellationToken cancellationToken = default)
    {
        var cart = await _cartRepository.GetByUserIdAsync(userId, cancellationToken);
        if (cart is not null)
        {
            await _cartRepository.ClearAsync(cart.Id, cancellationToken);
        }
    }

    private static CartDto MapCartDto(Cart cart)
    {
        return new CartDto
        {
            Id = cart.Id,
            UserId = cart.UserId,
            Items = cart.Items.Select(i => new CartItemDto
            {
                Id = i.Id,
                VariantId = i.VariantId,
                ProductName = i.Variant.Product.Name,
                SKU = i.Variant.SKU,
                UnitPrice = i.Variant.Price,
                Quantity = i.Quantity,
                AvailableStock = i.Variant.Inventory is null
                    ? 0
                    : i.Variant.Inventory.OnHandQuantity - i.Variant.Inventory.ReservedQuantity,
                IsVariantActive = i.Variant.IsActive && i.Variant.Product.IsActive
            }).ToList()
        };
    }
}
