using ECommerce.BLL.DTOs.Product;
using ECommerce.BLL.Services.Abstraction;
using ECommerce.PL.Configuration;
using ECommerce.PL.Extensions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace ECommerce.PL.Controllers;

[ApiController]
[Route("api/v1/products/{productId:int}/variants")]
[AllowAnonymous]
[EnableRateLimiting(RateLimitingExtensions.PublicApiPolicy)]
public class ProductVariantsController : ControllerBase
{
    private readonly IProductVariantService _variantService;

    public ProductVariantsController(IProductVariantService variantService)
    {
        _variantService = variantService;
    }

    /// <summary>Gets all variants belonging to the specified product.</summary>
    [HttpGet]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<ProductVariantDto>>>> GetByProduct(
        int productId,
        CancellationToken cancellationToken)
    {
        var variants = await _variantService.GetVariantsByProductAsync(productId, cancellationToken);
        return Ok(ApiResponse<IReadOnlyList<ProductVariantDto>>.Ok(variants));
    }

    /// <summary>Gets the details of a product variant.</summary>
    [HttpGet("{variantId:int}")]
    public async Task<ActionResult<ApiResponse<ProductVariantDto>>> GetDetails(
        int productId,
        int variantId,
        CancellationToken cancellationToken)
    {
        var variant = await _variantService.GetVariantDetailsAsync(variantId, cancellationToken);
        return Ok(ApiResponse<ProductVariantDto>.Ok(variant));
    }
}
