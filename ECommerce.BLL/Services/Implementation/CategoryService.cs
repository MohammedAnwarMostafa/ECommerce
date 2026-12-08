using AutoMapper;
using ECommerce.BLL.DTOs.Category;
using ECommerce.BLL.Exceptions;
using ECommerce.BLL.Services.Abstraction;
using ECommerce.DAL.Data;
using ECommerce.DAL.Entities;
using ECommerce.DAL.Repositories.Abstraction;

namespace ECommerce.BLL.Services.Implementation;

public class CategoryService : ICategoryService
{
    private readonly ICategoryRepository _categoryRepository;
    private readonly AppDbContext _context;
    private readonly IMapper _mapper;

    public CategoryService(ICategoryRepository categoryRepository, AppDbContext context, IMapper mapper)
    {
        _categoryRepository = categoryRepository;
        _context = context;
        _mapper = mapper;
    }

    public async Task<CategoryDto> CreateCategoryAsync(CreateCategoryDto dto, CancellationToken cancellationToken = default)
    {
        if (dto.ParentCategoryId.HasValue)
        {
            var parentExists = await _categoryRepository.ExistsAsync(dto.ParentCategoryId.Value, cancellationToken);
            if (!parentExists)
            {
                throw new NotFoundException($"Parent category with ID {dto.ParentCategoryId.Value} was not found.");
            }
        }

        var category = _mapper.Map<Category>(dto);
        category.IsActive = true;
        category.CreatedAt = DateTime.UtcNow;

        await _categoryRepository.AddAsync(category, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);

        return _mapper.Map<CategoryDto>(category);
    }

    public async Task<CategoryDto> UpdateCategoryAsync(int id, UpdateCategoryDto dto, CancellationToken cancellationToken = default)
    {
        var existing = await _categoryRepository.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException($"Category with ID {id} was not found.");

        if (dto.ParentCategoryId.HasValue)
        {
            if (dto.ParentCategoryId.Value == id)
            {
                throw new BusinessRuleException("A category cannot be its own parent.");
            }

            var parentExists = await _categoryRepository.ExistsAsync(dto.ParentCategoryId.Value, cancellationToken);
            if (!parentExists)
            {
                throw new NotFoundException($"Parent category with ID {dto.ParentCategoryId.Value} was not found.");
            }

            await EnsureNoCircularHierarchyAsync(id, dto.ParentCategoryId.Value, cancellationToken);
        }

        var updated = new Category
        {
            Id = existing.Id,
            Name = dto.Name,
            Description = dto.Description,
            ParentCategoryId = dto.ParentCategoryId,
            IsActive = dto.IsActive,
            CreatedAt = existing.CreatedAt,
            UpdatedAt = DateTime.UtcNow
        };

        await _categoryRepository.UpdateAsync(updated, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);

        return _mapper.Map<CategoryDto>(updated);
    }

    public async Task<CategoryDto> GetCategoryByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var category = await _categoryRepository.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException($"Category with ID {id} was not found.");

        return _mapper.Map<CategoryDto>(category);
    }

    public async Task<IReadOnlyList<CategoryTreeDto>> GetCategoryTreeAsync(bool activeOnly = true, CancellationToken cancellationToken = default)
    {
        var all = await _categoryRepository.GetTreeAsync(activeOnly, cancellationToken);
        var lookup = all.ToDictionary(c => c.Id, c => _mapper.Map<CategoryTreeDto>(c));
        var roots = new List<CategoryTreeDto>();

        foreach (var node in lookup.Values)
        {
            if (node.ParentCategoryId.HasValue && lookup.TryGetValue(node.ParentCategoryId.Value, out var parent))
            {
                parent.SubCategories.Add(node);
            }
            else
            {
                roots.Add(node);
            }
        }

        return roots;
    }

    public async Task<IReadOnlyList<CategoryDto>> GetActiveCategoriesAsync(CancellationToken cancellationToken = default)
    {
        var active = await _categoryRepository.GetTreeAsync(activeOnly: true, cancellationToken);
        return _mapper.Map<IReadOnlyList<CategoryDto>>(active);
    }

    public async Task DeactivateCategoryAsync(int id, CancellationToken cancellationToken = default)
    {
        var category = await _categoryRepository.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException($"Category with ID {id} was not found.");

        var activeChildren = await _categoryRepository.GetChildrenAsync(category.Id, activeOnly: true, cancellationToken);
        if (activeChildren.Count > 0)
        {
            throw new BusinessRuleException("Cannot deactivate a category that still has active subcategories.");
        }

        await _categoryRepository.DeactivateAsync(id, cancellationToken);
    }

    private async Task EnsureNoCircularHierarchyAsync(int categoryId, int newParentId, CancellationToken cancellationToken)
    {
        var allCategories = await _categoryRepository.GetTreeAsync(activeOnly: false, cancellationToken);
        var parentMap = allCategories.ToDictionary(c => c.Id, c => c.ParentCategoryId);

        int? current = newParentId;
        while (current.HasValue)
        {
            if (current.Value == categoryId)
            {
                throw new BusinessRuleException("Circular category hierarchy is not allowed.");
            }

            current = parentMap.TryGetValue(current.Value, out var nextParent) ? nextParent : null;
        }
    }
}
