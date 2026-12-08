using ECommerce.BLL.DTOs.Product;
using ECommerce.BLL.Results;
using ECommerce.BLL.Services.Abstraction;
using ECommerce.PL.Configuration;
using ECommerce.PL.Extensions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace ECommerce.PL.Controllers;

[ApiController]
[Route("api/v1/products")]
[AllowAnonymous]
[EnableRateLimiting(RateLimitingExtensions.PublicApiPolicy)]
public class ProductsController : ControllerBase
{
    private readonly IProductService _productService;
    private readonly IProductVariantService _variantService;

    public ProductsController(IProductService productService, IProductVariantService variantService)
    {
        _productService = productService;
        _variantService = variantService;
    }

    /// <summary>Gets a paginated list of active products matching the supplied filters.</summary>
    [HttpGet]
    public async Task<ActionResult<ApiResponse<PagedResult<ProductListDto>>>> GetAll(
        [FromQuery] ProductFilterDto filter,
        CancellationToken cancellationToken)
    {
        var result = await _productService.GetProductsAsync(filter, activeOnly: true, cancellationToken);
        return Ok(ApiResponse<PagedResult<ProductListDto>>.Ok(result));
    }

    /// <summary>Gets the details of an active product by its identifier.</summary>
    [HttpGet("{id:int}")]
    public async Task<ActionResult<ApiResponse<ProductDetailsDto>>> GetById(int id, CancellationToken cancellationToken)
    {
        var product = await _productService.GetProductByIdAsync(id, activeOnly: true, cancellationToken);
        return Ok(ApiResponse<ProductDetailsDto>.Ok(product));
    }

    /// <summary>Gets the details of an active product by its URL slug.</summary>
    [HttpGet("slug/{slug}")]
    public async Task<ActionResult<ApiResponse<ProductDetailsDto>>> GetBySlug(string slug, CancellationToken cancellationToken)
    {
        var product = await _productService.GetProductBySlugAsync(slug, activeOnly: true, cancellationToken);
        return Ok(ApiResponse<ProductDetailsDto>.Ok(product));
    }

    /// <summary>Gets the variants available for an active product.</summary>
    [HttpGet("{id:int}/variants")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<ProductVariantDto>>>> GetVariants(int id, CancellationToken cancellationToken)
    {
        var variants = await _variantService.GetVariantsByProductAsync(id, cancellationToken);
        return Ok(ApiResponse<IReadOnlyList<ProductVariantDto>>.Ok(variants));
    }
}
