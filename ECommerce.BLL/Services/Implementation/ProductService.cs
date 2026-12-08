using AutoMapper;
using ECommerce.BLL.DTOs.Product;
using ECommerce.BLL.Exceptions;
using ECommerce.BLL.Results;
using ECommerce.BLL.Services.Abstraction;
using ECommerce.DAL.Data;
using ECommerce.DAL.Entities;
using ECommerce.DAL.Repositories.Abstraction;
using Microsoft.EntityFrameworkCore;

namespace ECommerce.BLL.Services.Implementation;

public class ProductService : IProductService
{
    private readonly IProductRepository _productRepository;
    private readonly ICategoryRepository _categoryRepository;
    private readonly AppDbContext _context;
    private readonly IMapper _mapper;

    public ProductService(
        IProductRepository productRepository,
        ICategoryRepository categoryRepository,
        AppDbContext context,
        IMapper mapper)
    {
        _productRepository = productRepository;
        _categoryRepository = categoryRepository;
        _context = context;
        _mapper = mapper;
    }

    public async Task<ProductDetailsDto> CreateProductAsync(CreateProductDto dto, CancellationToken cancellationToken = default)
    {
        var category = await _categoryRepository.GetByIdAsync(dto.CategoryId, cancellationToken)
            ?? throw new NotFoundException($"Category with ID {dto.CategoryId} was not found.");

        if (!category.IsActive)
        {
            throw new BusinessRuleException("Cannot create a product under an inactive category.");
        }

        if (await _productRepository.ExistsBySlugAsync(dto.Slug, null, cancellationToken))
        {
            throw new ConflictException($"A product with slug '{dto.Slug}' already exists.");
        }

        var product = _mapper.Map<Product>(dto);
        product.IsActive = false; // Activated once variants & images are configured, or via ActivateProductAsync
        product.CreatedAt = DateTime.UtcNow;

        await _productRepository.AddAsync(product, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);

        return await GetProductByIdAsync(product.Id, activeOnly: false, cancellationToken);
    }

    public async Task<ProductDetailsDto> UpdateProductAsync(int id, UpdateProductDto dto, CancellationToken cancellationToken = default)
    {
        var existing = await _productRepository.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException($"Product with ID {id} was not found.");

        var category = await _categoryRepository.GetByIdAsync(dto.CategoryId, cancellationToken)
            ?? throw new NotFoundException($"Category with ID {dto.CategoryId} was not found.");

        if (!category.IsActive)
        {
            throw new BusinessRuleException("Cannot assign a product to an inactive category.");
        }

        if (await _productRepository.ExistsBySlugAsync(dto.Slug, id, cancellationToken))
        {
            throw new ConflictException($"A product with slug '{dto.Slug}' already exists.");
        }

        var updated = new Product
        {
            Id = existing.Id,
            CategoryId = dto.CategoryId,
            Name = dto.Name,
            Slug = dto.Slug,
            Description = dto.Description,
            Brand = dto.Brand,
            IsActive = existing.IsActive,
            CreatedAt = existing.CreatedAt,
            UpdatedAt = DateTime.UtcNow
        };

        await _productRepository.UpdateAsync(updated, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);

        return await GetProductByIdAsync(id, activeOnly: false, cancellationToken);
    }

    public async Task<ProductDetailsDto> GetProductByIdAsync(int id, bool activeOnly = true, CancellationToken cancellationToken = default)
    {
        var product = await _productRepository.GetWithDetailsAsync(id, cancellationToken)
            ?? throw new NotFoundException($"Product with ID {id} was not found.");

        if (activeOnly && !product.IsActive)
        {
            throw new NotFoundException($"Product with ID {id} was not found.");
        }

        return _mapper.Map<ProductDetailsDto>(product);
    }

    public async Task<ProductDetailsDto> GetProductBySlugAsync(string slug, bool activeOnly = true, CancellationToken cancellationToken = default)
    {
        var product = await _productRepository.GetBySlugAsync(slug, cancellationToken)
            ?? throw new NotFoundException($"Product with slug '{slug}' was not found.");

        if (activeOnly && !product.IsActive)
        {
            throw new NotFoundException($"Product with slug '{slug}' was not found.");
        }

        return await GetProductByIdAsync(product.Id, activeOnly, cancellationToken);
    }

    public async Task<PagedResult<ProductListDto>> GetProductsAsync(ProductFilterDto filter, bool activeOnly = true, CancellationToken cancellationToken = default)
    {
        var pageNumber = filter.PageNumber < 1 ? 1 : filter.PageNumber;
        var pageSize = filter.PageSize is < 1 or > 100 ? 20 : filter.PageSize;

        var query = _context.Products
            .AsNoTracking()
            .Include(p => p.Images)
            .Include(p => p.Variants)
                .ThenInclude(v => v.Inventory)
            .AsQueryable();

        if (activeOnly)
        {
            query = query.Where(p => p.IsActive);
        }

        if (filter.CategoryId.HasValue)
        {
            query = query.Where(p => p.CategoryId == filter.CategoryId.Value);
        }

        if (!string.IsNullOrWhiteSpace(filter.Brand))
        {
            var brand = filter.Brand.Trim();
            query = query.Where(p => p.Brand != null && p.Brand == brand);
        }

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var search = filter.Search.Trim();
            query = query.Where(p =>
                p.Name.Contains(search) ||
                (p.Brand != null && p.Brand.Contains(search)) ||
                (p.Description != null && p.Description.Contains(search)));
        }

        if (filter.MinPrice.HasValue)
        {
            query = query.Where(p => p.Variants.Any(v => v.IsActive && v.Price >= filter.MinPrice.Value));
        }

        if (filter.MaxPrice.HasValue)
        {
            query = query.Where(p => p.Variants.Any(v => v.IsActive && v.Price <= filter.MaxPrice.Value));
        }

        if (filter.AvailableOnly)
        {
            query = query.Where(p => p.Variants.Any(v =>
                v.IsActive &&
                v.Inventory != null &&
                (v.Inventory.OnHandQuantity - v.Inventory.ReservedQuantity) > 0));
        }

        query = (filter.SortBy?.ToLowerInvariant(), filter.SortDescending) switch
        {
            ("name", false) => query.OrderBy(p => p.Name),
            ("name", true) => query.OrderByDescending(p => p.Name),
            ("price", false) => query.OrderBy(p => p.Variants.Where(v => v.IsActive).Min(v => (decimal?)v.Price) ?? decimal.MaxValue),
            ("price", true) => query.OrderByDescending(p => p.Variants.Where(v => v.IsActive).Max(v => (decimal?)v.Price) ?? 0m),
            _ => filter.SortDescending ? query.OrderByDescending(p => p.CreatedAt) : query.OrderBy(p => p.CreatedAt)
        };

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<ProductListDto>
        {
            Items = _mapper.Map<IReadOnlyList<ProductListDto>>(items),
            PageNumber = pageNumber,
            PageSize = pageSize,
            TotalCount = totalCount
        };
    }

    public async Task ActivateProductAsync(int id, CancellationToken cancellationToken = default)
    {
        var product = await _productRepository.GetWithDetailsAsync(id, cancellationToken)
            ?? throw new NotFoundException($"Product with ID {id} was not found.");

        if (!product.Variants.Any(v => v.IsActive && v.Inventory != null))
        {
            throw new BusinessRuleException("Cannot activate a product without at least one active variant with an inventory record.");
        }

        await _context.Products
            .Where(p => p.Id == id)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(p => p.IsActive, true)
                .SetProperty(p => p.UpdatedAt, DateTime.UtcNow),
                cancellationToken);
    }

    public async Task DeactivateProductAsync(int id, CancellationToken cancellationToken = default)
    {
        var exists = await _productRepository.GetByIdAsync(id, cancellationToken);
        if (exists is null)
        {
            throw new NotFoundException($"Product with ID {id} was not found.");
        }

        await _productRepository.DeactivateAsync(id, cancellationToken);
    }
}
