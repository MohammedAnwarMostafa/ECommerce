using ECommerce.BLL.DTOs.Category;

namespace ECommerce.BLL.Services.Abstraction;

public interface ICategoryService
{
    Task<CategoryDto> CreateCategoryAsync(CreateCategoryDto dto, CancellationToken cancellationToken = default);
    Task<CategoryDto> UpdateCategoryAsync(int id, UpdateCategoryDto dto, CancellationToken cancellationToken = default);
    Task<CategoryDto> GetCategoryByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<CategoryTreeDto>> GetCategoryTreeAsync(bool activeOnly = true, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<CategoryDto>> GetActiveCategoriesAsync(CancellationToken cancellationToken = default);
    Task DeactivateCategoryAsync(int id, CancellationToken cancellationToken = default);
}
