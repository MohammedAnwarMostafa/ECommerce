using AutoMapper;
using ECommerce.BLL.DTOs.Product;
using ECommerce.BLL.Exceptions;
using ECommerce.BLL.Services.Abstraction;
using ECommerce.DAL.Data;
using ECommerce.DAL.Entities;
using ECommerce.DAL.Enums;
using Microsoft.EntityFrameworkCore;

namespace ECommerce.BLL.Services.Implementation;

public class ProductVariantService : IProductVariantService
{
    private readonly AppDbContext _context;
    private readonly IMapper _mapper;

    public ProductVariantService(AppDbContext context, IMapper mapper)
    {
        _context = context;
        _mapper = mapper;
    }

    public async Task<ProductVariantDto> CreateVariantAsync(CreateProductVariantDto dto, CancellationToken cancellationToken = default)
    {
        var product = await _context.Products
            .Include(p => p.Options)
                .ThenInclude(o => o.Values)
            .Include(p => p.Variants)
                .ThenInclude(v => v.VariantOptionValues)
            .FirstOrDefaultAsync(p => p.Id == dto.ProductId, cancellationToken)
            ?? throw new NotFoundException($"Product with ID {dto.ProductId} was not found.");

        if (await _context.ProductVariants.AnyAsync(v => v.SKU == dto.SKU, cancellationToken))
        {
            throw new ConflictException($"SKU '{dto.SKU}' already exists.");
        }

        if (dto.Price < 0)
        {
            throw new BusinessRuleException("Variant price cannot be negative.");
        }

        if (dto.CompareAtPrice.HasValue && dto.CompareAtPrice.Value <= dto.Price)
        {
            throw new BusinessRuleException("CompareAtPrice must be greater than Price.");
        }

        // Validate option values belong to this product and cover each option once
        var distinctValueIds = dto.OptionValueIds.Distinct().ToList();
        var allProductOptionValues = product.Options.SelectMany(o => o.Values).ToDictionary(v => v.Id);

        var selectedValues = new List<ProductOptionValue>();
        foreach (var valueId in distinctValueIds)
        {
            if (!allProductOptionValues.TryGetValue(valueId, out var optionValue))
            {
                throw new BusinessRuleException($"Option value ID {valueId} does not belong to product {dto.ProductId}.");
            }
            selectedValues.Add(optionValue);
        }

        if (selectedValues.GroupBy(v => v.ProductOptionId).Any(g => g.Count() > 1))
        {
            throw new BusinessRuleException("A variant cannot have multiple values for the same product option.");
        }

        if (product.Options.Count > 0 && selectedValues.Count != product.Options.Count)
        {
            throw new BusinessRuleException("All product options must have a value assigned for the variant.");
        }

        // Prevent duplicate option value combination
        var newCombination = distinctValueIds.OrderBy(id => id).ToList();
        foreach (var existingVariant in product.Variants)
        {
            var existingCombo = existingVariant.VariantOptionValues
                .Select(vov => vov.ProductOptionValueId)
                .OrderBy(id => id)
                .ToList();

            if (existingCombo.SequenceEqual(newCombination))
            {
                throw new ConflictException("A variant with the same option combination already exists for this product.");
            }
        }

        var variant = new ProductVariant
        {
            ProductId = dto.ProductId,
            SKU = dto.SKU,
            Price = dto.Price,
            CompareAtPrice = dto.CompareAtPrice,
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            VariantOptionValues = distinctValueIds.Select(id => new VariantOptionValue
            {
                ProductOptionValueId = id
            }).ToList(),
            Inventory = new Inventory
            {
                OnHandQuantity = dto.InitialStock,
                ReservedQuantity = 0,
                UpdatedAt = DateTime.UtcNow
            }
        };

        if (dto.InitialStock > 0)
        {
            variant.Inventory.Transactions.Add(new InventoryTransaction
            {
                TransactionType = InventoryTransactionType.StockIn,
                Quantity = dto.InitialStock,
                ReferenceType = InventoryReferenceType.ManualAdjustment,
                Notes = "Initial variant stock",
                CreatedAt = DateTime.UtcNow
            });
        }

        _context.ProductVariants.Add(variant);
        await _context.SaveChangesAsync(cancellationToken);

        return await GetVariantDetailsAsync(variant.Id, cancellationToken);
    }

    public async Task<ProductVariantDto> UpdateVariantAsync(int id, UpdateProductVariantDto dto, CancellationToken cancellationToken = default)
    {
        var variant = await _context.ProductVariants
            .FirstOrDefaultAsync(v => v.Id == id, cancellationToken)
            ?? throw new NotFoundException($"Variant with ID {id} was not found.");

        if (await _context.ProductVariants.AnyAsync(v => v.SKU == dto.SKU && v.Id != id, cancellationToken))
        {
            throw new ConflictException($"SKU '{dto.SKU}' already exists.");
        }

        if (dto.Price < 0)
        {
            throw new BusinessRuleException("Variant price cannot be negative.");
        }

        if (dto.CompareAtPrice.HasValue && dto.CompareAtPrice.Value <= dto.Price)
        {
            throw new BusinessRuleException("CompareAtPrice must be greater than Price.");
        }

        variant.SKU = dto.SKU;
        variant.Price = dto.Price;
        variant.CompareAtPrice = dto.CompareAtPrice;

        await _context.SaveChangesAsync(cancellationToken);

        return await GetVariantDetailsAsync(id, cancellationToken);
    }

    public async Task<IReadOnlyList<ProductVariantDto>> GetVariantsByProductAsync(int productId, CancellationToken cancellationToken = default)
    {
        var variants = await _context.ProductVariants
            .AsNoTracking()
            .Include(v => v.Inventory)
            .Include(v => v.VariantOptionValues)
                .ThenInclude(vov => vov.ProductOptionValue)
                    .ThenInclude(pov => pov.ProductOption)
            .Where(v => v.ProductId == productId)
            .ToListAsync(cancellationToken);

        return _mapper.Map<IReadOnlyList<ProductVariantDto>>(variants);
    }

    public async Task<ProductVariantDto> GetVariantDetailsAsync(int id, CancellationToken cancellationToken = default)
    {
        var variant = await _context.ProductVariants
            .AsNoTracking()
            .Include(v => v.Inventory)
            .Include(v => v.VariantOptionValues)
                .ThenInclude(vov => vov.ProductOptionValue)
                    .ThenInclude(pov => pov.ProductOption)
            .FirstOrDefaultAsync(v => v.Id == id, cancellationToken)
            ?? throw new NotFoundException($"Variant with ID {id} was not found.");

        return _mapper.Map<ProductVariantDto>(variant);
    }

    public async Task ActivateVariantAsync(int id, CancellationToken cancellationToken = default)
    {
        var variant = await _context.ProductVariants
            .Include(v => v.Inventory)
            .FirstOrDefaultAsync(v => v.Id == id, cancellationToken)
            ?? throw new NotFoundException($"Variant with ID {id} was not found.");

        if (variant.Inventory is null)
        {
            throw new BusinessRuleException("Cannot activate a variant without an inventory record.");
        }

        variant.IsActive = true;
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task DeactivateVariantAsync(int id, CancellationToken cancellationToken = default)
    {
        var variant = await _context.ProductVariants
            .FirstOrDefaultAsync(v => v.Id == id, cancellationToken)
            ?? throw new NotFoundException($"Variant with ID {id} was not found.");

        variant.IsActive = false;
        await _context.SaveChangesAsync(cancellationToken);
    }
}
