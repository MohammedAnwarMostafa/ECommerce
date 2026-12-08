using ECommerce.BLL.DTOs.Product;
using ECommerce.BLL.Services.Abstraction;
using ECommerce.PL.Configuration;
using ECommerce.PL.Extensions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace ECommerce.PL.Controllers.Admin;

[ApiController]
[Route("api/v1/admin/products/{productId:int}/variants")]
[Authorize(Policy = AuthorizationExtensions.ManageCatalog)]
[EnableRateLimiting(RateLimitingExtensions.AdminApiPolicy)]
public class AdminProductVariantsController : ControllerBase
{
    private readonly IProductVariantService _variantService;

    public AdminProductVariantsController(IProductVariantService variantService)
    {
        _variantService = variantService;
    }

    /// <summary>Creates a variant for the specified product.</summary>
    [HttpPost]
    public async Task<ActionResult<ApiResponse<ProductVariantDto>>> Create(
        int productId,
        [FromBody] CreateProductVariantDto dto,
        CancellationToken cancellationToken)
    {
        dto.ProductId = productId;
        var created = await _variantService.CreateVariantAsync(dto, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, ApiResponse<ProductVariantDto>.Ok(created, "Variant created."));
    }

    /// <summary>Updates a variant belonging to the specified product.</summary>
    [HttpPut("{variantId:int}")]
    public async Task<ActionResult<ApiResponse<ProductVariantDto>>> Update(
        int productId,
        int variantId,
        [FromBody] UpdateProductVariantDto dto,
        CancellationToken cancellationToken)
    {
        var updated = await _variantService.UpdateVariantAsync(variantId, dto, cancellationToken);
        return Ok(ApiResponse<ProductVariantDto>.Ok(updated, "Variant updated."));
    }

    /// <summary>Activates a product variant.</summary>
    [HttpPatch("{variantId:int}/activate")]
    public async Task<IActionResult> Activate(int productId, int variantId, CancellationToken cancellationToken)
    {
        await _variantService.ActivateVariantAsync(variantId, cancellationToken);
        return NoContent();
    }

    /// <summary>Deactivates a product variant.</summary>
    [HttpPatch("{variantId:int}/deactivate")]
    public async Task<IActionResult> Deactivate(int productId, int variantId, CancellationToken cancellationToken)
    {
        await _variantService.DeactivateVariantAsync(variantId, cancellationToken);
        return NoContent();
    }
}
