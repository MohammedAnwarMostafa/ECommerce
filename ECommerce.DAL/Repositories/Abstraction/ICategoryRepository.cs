using ECommerce.DAL.Entities;

namespace ECommerce.DAL.Repositories.Abstraction;

public interface ICategoryRepository
{
    Task<Category?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Category>> GetTreeAsync(bool activeOnly = true, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Category>> GetChildrenAsync(int parentCategoryId, bool activeOnly = true, CancellationToken cancellationToken = default);
    Task<bool> ExistsAsync(int id, CancellationToken cancellationToken = default);
    Task<bool> HasProductsAsync(int id, CancellationToken cancellationToken = default);
    Task AddAsync(Category category, CancellationToken cancellationToken = default);
    Task UpdateAsync(Category category, CancellationToken cancellationToken = default);
    Task DeactivateAsync(int id, CancellationToken cancellationToken = default);
}
