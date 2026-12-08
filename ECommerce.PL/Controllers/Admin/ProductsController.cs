using ECommerce.BLL.DTOs.Product;
using ECommerce.BLL.Services.Abstraction;
using ECommerce.PL.Configuration;
using ECommerce.PL.Extensions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace ECommerce.PL.Controllers.Admin;

[ApiController]
[Route("api/v1/admin/products")]
[Authorize(Policy = AuthorizationExtensions.ManageCatalog)]
[EnableRateLimiting(RateLimitingExtensions.AdminApiPolicy)]
public class AdminProductsController : ControllerBase
{
    private readonly IProductService _productService;

    public AdminProductsController(IProductService productService)
    {
        _productService = productService;
    }

    /// <summary>Creates a new product in the catalog.</summary>
    [HttpPost]
    public async Task<ActionResult<ApiResponse<ProductDetailsDto>>> Create(
        [FromBody] CreateProductDto dto,
        CancellationToken cancellationToken)
    {
        var created = await _productService.CreateProductAsync(dto, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, ApiResponse<ProductDetailsDto>.Ok(created, "Product created."));
    }

    /// <summary>Updates an existing product in the catalog.</summary>
    [HttpPut("{id:int}")]
    public async Task<ActionResult<ApiResponse<ProductDetailsDto>>> Update(
        int id,
        [FromBody] UpdateProductDto dto,
        CancellationToken cancellationToken)
    {
        var updated = await _productService.UpdateProductAsync(id, dto, cancellationToken);
        return Ok(ApiResponse<ProductDetailsDto>.Ok(updated, "Product updated."));
    }

    /// <summary>Activates a product in the catalog.</summary>
    [HttpPatch("{id:int}/activate")]
    public async Task<IActionResult> Activate(int id, CancellationToken cancellationToken)
    {
        await _productService.ActivateProductAsync(id, cancellationToken);
        return NoContent();
    }

    /// <summary>Deactivates a product in the catalog.</summary>
    [HttpPatch("{id:int}/deactivate")]
    public async Task<IActionResult> Deactivate(int id, CancellationToken cancellationToken)
    {
        await _productService.DeactivateProductAsync(id, cancellationToken);
        return NoContent();
    }
}
