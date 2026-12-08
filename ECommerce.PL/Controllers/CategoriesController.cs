using ECommerce.BLL.DTOs.Category;
using ECommerce.BLL.Services.Abstraction;
using ECommerce.PL.Configuration;
using ECommerce.PL.Extensions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace ECommerce.PL.Controllers;

[ApiController]
[Route("api/v1/categories")]
[EnableRateLimiting(RateLimitingExtensions.PublicApiPolicy)]
public class CategoriesController : ControllerBase
{
    private readonly ICategoryService _categoryService;

    public CategoriesController(ICategoryService categoryService)
    {
        _categoryService = categoryService;
    }

    /// <summary>Gets all active product categories.</summary>
    [HttpGet]
    [AllowAnonymous]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<CategoryDto>>>> GetAll(CancellationToken cancellationToken)
    {
        var categories = await _categoryService.GetActiveCategoriesAsync(cancellationToken);
        return Ok(ApiResponse<IReadOnlyList<CategoryDto>>.Ok(categories));
    }

    /// <summary>Gets active categories arranged as a parent-child tree.</summary>
    [HttpGet("tree")]
    [AllowAnonymous]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<CategoryTreeDto>>>> GetTree(CancellationToken cancellationToken)
    {
        var tree = await _categoryService.GetCategoryTreeAsync(activeOnly: true, cancellationToken);
        return Ok(ApiResponse<IReadOnlyList<CategoryTreeDto>>.Ok(tree));
    }

    /// <summary>Gets a category by its identifier.</summary>
    [HttpGet("{id:int}")]
    [AllowAnonymous]
    public async Task<ActionResult<ApiResponse<CategoryDto>>> GetById(int id, CancellationToken cancellationToken)
    {
        var category = await _categoryService.GetCategoryByIdAsync(id, cancellationToken);
        return Ok(ApiResponse<CategoryDto>.Ok(category));
    }

    /// <summary>Creates a product category. Requires catalog management permission.</summary>
    [HttpPost]
    [Authorize(Policy = AuthorizationExtensions.ManageCatalog)]
    public async Task<ActionResult<ApiResponse<CategoryDto>>> Create(
        [FromBody] CreateCategoryDto dto,
        CancellationToken cancellationToken)
    {
        var created = await _categoryService.CreateCategoryAsync(dto, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, ApiResponse<CategoryDto>.Ok(created, "Category created."));
    }

    /// <summary>Updates a category. Requires catalog management permission.</summary>
    [HttpPut("{id:int}")]
    [Authorize(Policy = AuthorizationExtensions.ManageCatalog)]
    public async Task<ActionResult<ApiResponse<CategoryDto>>> Update(
        int id,
        [FromBody] UpdateCategoryDto dto,
        CancellationToken cancellationToken)
    {
        var updated = await _categoryService.UpdateCategoryAsync(id, dto, cancellationToken);
        return Ok(ApiResponse<CategoryDto>.Ok(updated, "Category updated."));
    }

    /// <summary>Deactivates a category. Requires catalog management permission.</summary>
    [HttpPatch("{id:int}/deactivate")]
    [Authorize(Policy = AuthorizationExtensions.ManageCatalog)]
    public async Task<IActionResult> Deactivate(int id, CancellationToken cancellationToken)
    {
        await _categoryService.DeactivateCategoryAsync(id, cancellationToken);
        return NoContent();
    }
}
