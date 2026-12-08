using ECommerce.BLL.DTOs.Inventory;
using ECommerce.BLL.Services.Abstraction;
using ECommerce.PL.Configuration;
using ECommerce.PL.Extensions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace ECommerce.PL.Controllers.Admin;

[ApiController]
[Route("api/v1/admin/inventory")]
[Authorize(Policy = AuthorizationExtensions.ManageInventory)]
[EnableRateLimiting(RateLimitingExtensions.AdminApiPolicy)]
public class InventoryController : ControllerBase
{
    private readonly IInventoryService _inventoryService;

    public InventoryController(IInventoryService inventoryService)
    {
        _inventoryService = inventoryService;
    }

    /// <summary>Gets the current inventory for a product variant.</summary>
    [HttpGet("{variantId:int}")]
    public async Task<ActionResult<ApiResponse<InventoryDto>>> GetByVariant(int variantId, CancellationToken cancellationToken)
    {
        var inventory = await _inventoryService.GetInventoryAsync(variantId, cancellationToken);
        return Ok(ApiResponse<InventoryDto>.Ok(inventory));
    }

    /// <summary>Adds stock to the inventory of a product variant.</summary>
    [HttpPost("stock-in")]
    public async Task<ActionResult<ApiResponse<InventoryDto>>> StockIn(
        [FromBody] AddStockDto dto,
        CancellationToken cancellationToken)
    {
        var adminUserId = User.GetRequiredUserId();
        var inventory = await _inventoryService.AddStockAsync(dto, adminUserId, cancellationToken);
        return Ok(ApiResponse<InventoryDto>.Ok(inventory, "Stock added."));
    }

    /// <summary>Adjusts the inventory quantity of a product variant.</summary>
    [HttpPost("adjustments")]
    public async Task<ActionResult<ApiResponse<InventoryDto>>> Adjust(
        [FromBody] AdjustStockDto dto,
        CancellationToken cancellationToken)
    {
        var adminUserId = User.GetRequiredUserId();
        var inventory = await _inventoryService.AdjustStockAsync(dto, adminUserId, cancellationToken);
        return Ok(ApiResponse<InventoryDto>.Ok(inventory, "Stock adjusted."));
    }

    /// <summary>Gets the stock transaction history for a product variant.</summary>
    [HttpGet("{variantId:int}/history")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<InventoryTransactionDto>>>> GetHistory(
        int variantId,
        CancellationToken cancellationToken)
    {
        var history = await _inventoryService.GetStockHistoryAsync(variantId, cancellationToken);
        return Ok(ApiResponse<IReadOnlyList<InventoryTransactionDto>>.Ok(history));
    }
}
