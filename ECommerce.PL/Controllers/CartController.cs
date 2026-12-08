using ECommerce.BLL.DTOs.Cart;
using ECommerce.BLL.Services.Abstraction;
using ECommerce.PL.Configuration;
using ECommerce.PL.Extensions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ECommerce.PL.Controllers;

[ApiController]
[Route("api/v1/cart")]
[Authorize(Policy = AuthorizationExtensions.AccessCustomerResources)]
public class CartController : ControllerBase
{
    private readonly ICartService _cartService;

    public CartController(ICartService cartService)
    {
        _cartService = cartService;
    }

    /// <summary>Gets the authenticated customer's shopping cart.</summary>
    [HttpGet]
    public async Task<ActionResult<ApiResponse<CartDto>>> GetMyCart(CancellationToken cancellationToken)
    {
        var userId = User.GetRequiredUserId();
        var cart = await _cartService.GetMyCartAsync(userId, cancellationToken);
        return Ok(ApiResponse<CartDto>.Ok(cart));
    }

    /// <summary>Adds a product variant and quantity to the authenticated customer's cart.</summary>
    [HttpPost("items")]
    public async Task<ActionResult<ApiResponse<CartDto>>> AddItem(
        [FromBody] AddCartItemDto dto,
        CancellationToken cancellationToken)
    {
        var userId = User.GetRequiredUserId();
        var cart = await _cartService.AddItemAsync(userId, dto, cancellationToken);
        return Ok(ApiResponse<CartDto>.Ok(cart, "Item added to cart."));
    }

    /// <summary>Changes the quantity of a product variant in the authenticated customer's cart.</summary>
    [HttpPut("items/{variantId:int}")]
    public async Task<ActionResult<ApiResponse<CartDto>>> UpdateQuantity(
        int variantId,
        [FromBody] UpdateCartItemDto dto,
        CancellationToken cancellationToken)
    {
        var userId = User.GetRequiredUserId();
        var cart = await _cartService.UpdateQuantityAsync(userId, variantId, dto, cancellationToken);
        return Ok(ApiResponse<CartDto>.Ok(cart, "Cart item updated."));
    }

    /// <summary>Removes a product variant from the authenticated customer's cart.</summary>
    [HttpDelete("items/{variantId:int}")]
    public async Task<ActionResult<ApiResponse<CartDto>>> RemoveItem(int variantId, CancellationToken cancellationToken)
    {
        var userId = User.GetRequiredUserId();
        var cart = await _cartService.RemoveItemAsync(userId, variantId, cancellationToken);
        return Ok(ApiResponse<CartDto>.Ok(cart, "Item removed from cart."));
    }

    /// <summary>Removes all items from the authenticated customer's cart.</summary>
    [HttpDelete("items")]
    public async Task<IActionResult> ClearCart(CancellationToken cancellationToken)
    {
        var userId = User.GetRequiredUserId();
        await _cartService.ClearCartAsync(userId, cancellationToken);
        return NoContent();
    }
}
