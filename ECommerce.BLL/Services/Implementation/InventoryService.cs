using AutoMapper;
using ECommerce.BLL.DTOs.Inventory;
using ECommerce.BLL.Exceptions;
using ECommerce.BLL.Services.Abstraction;
using ECommerce.DAL.Data;
using ECommerce.DAL.Enums;
using ECommerce.DAL.Repositories.Abstraction;
using Microsoft.EntityFrameworkCore;

namespace ECommerce.BLL.Services.Implementation;

public class InventoryService : IInventoryService
{
    private readonly IInventoryRepository _inventoryRepository;
    private readonly AppDbContext _context;
    private readonly IMapper _mapper;

    public InventoryService(IInventoryRepository inventoryRepository, AppDbContext context, IMapper mapper)
    {
        _inventoryRepository = inventoryRepository;
        _context = context;
        _mapper = mapper;
    }

    public async Task<InventoryDto> GetInventoryAsync(int variantId, CancellationToken cancellationToken = default)
    {
        var inventory = await _inventoryRepository.GetByVariantIdAsync(variantId, cancellationToken)
            ?? throw new NotFoundException($"Inventory for variant {variantId} was not found.");

        return _mapper.Map<InventoryDto>(inventory);
    }

    public async Task<int> GetAvailableStockAsync(int variantId, CancellationToken cancellationToken = default)
    {
        var available = await _inventoryRepository.GetAvailableQuantityAsync(variantId, cancellationToken)
            ?? throw new NotFoundException($"Inventory for variant {variantId} was not found.");

        return available;
    }

    public async Task<InventoryDto> AddStockAsync(AddStockDto dto, string? adminUserId = null, CancellationToken cancellationToken = default)
    {
        if (dto.Quantity <= 0)
        {
            throw new BusinessRuleException("Stock quantity to add must be greater than zero.");
        }

        var success = await _inventoryRepository.IncreaseStockAsync(
            dto.VariantId,
            dto.Quantity,
            InventoryReferenceType.ManualAdjustment,
            null,
            dto.Notes,
            adminUserId,
            cancellationToken);

        if (!success)
        {
            throw new NotFoundException($"Inventory for variant {dto.VariantId} was not found.");
        }

        await _context.SaveChangesAsync(cancellationToken);

        return await GetInventoryAsync(dto.VariantId, cancellationToken);
    }

    public async Task<InventoryDto> AdjustStockAsync(AdjustStockDto dto, string? adminUserId = null, CancellationToken cancellationToken = default)
    {
        if (dto.QuantityDelta == 0)
        {
            throw new BusinessRuleException("Adjustment quantity delta cannot be zero.");
        }

        var existing = await _inventoryRepository.GetByVariantIdAsync(dto.VariantId, cancellationToken)
            ?? throw new NotFoundException($"Inventory for variant {dto.VariantId} was not found.");

        if (existing.OnHandQuantity + dto.QuantityDelta < existing.ReservedQuantity)
        {
            throw new BusinessRuleException("Cannot adjust on-hand quantity below reserved quantity.");
        }

        var success = await _inventoryRepository.AdjustStockAsync(
            dto.VariantId,
            dto.QuantityDelta,
            dto.Notes,
            adminUserId,
            cancellationToken);

        if (!success)
        {
            throw new ConflictException("Inventory adjustment failed due to concurrent stock change.");
        }

        await _context.SaveChangesAsync(cancellationToken);

        return await GetInventoryAsync(dto.VariantId, cancellationToken);
    }

    public async Task<IReadOnlyList<InventoryTransactionDto>> GetStockHistoryAsync(int variantId, CancellationToken cancellationToken = default)
    {
        var inventory = await _inventoryRepository.GetByVariantIdAsync(variantId, cancellationToken)
            ?? throw new NotFoundException($"Inventory for variant {variantId} was not found.");

        var transactions = await _context.InventoryTransactions
            .AsNoTracking()
            .Where(t => t.InventoryId == inventory.Id)
            .OrderByDescending(t => t.CreatedAt)
            .ToListAsync(cancellationToken);

        return _mapper.Map<IReadOnlyList<InventoryTransactionDto>>(transactions);
    }
}
