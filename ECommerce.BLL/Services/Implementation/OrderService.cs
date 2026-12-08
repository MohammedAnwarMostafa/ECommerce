using AutoMapper;
using ECommerce.BLL.DTOs.Order;
using ECommerce.BLL.Exceptions;
using ECommerce.BLL.Results;
using ECommerce.BLL.Services.Abstraction;
using ECommerce.DAL.Data;
using ECommerce.DAL.Entities;
using ECommerce.DAL.Enums;
using ECommerce.DAL.Repositories.Abstraction;
using Microsoft.EntityFrameworkCore;

namespace ECommerce.BLL.Services.Implementation;

public class OrderService : IOrderService
{
    private const decimal FreeShippingThreshold = 1000m;
    private const decimal StandardShippingCost = 50m;

    private static readonly Dictionary<OrderStatus, OrderStatus[]> AllowedTransitions = new()
    {
        [OrderStatus.Pending] = [OrderStatus.Confirmed, OrderStatus.Cancelled],
        [OrderStatus.Confirmed] = [OrderStatus.Processing, OrderStatus.Cancelled],
        [OrderStatus.Processing] = [OrderStatus.Shipped, OrderStatus.Cancelled],
        [OrderStatus.Shipped] = [OrderStatus.Delivered],
        [OrderStatus.Delivered] = [],
        [OrderStatus.Cancelled] = []
    };

    private readonly IOrderRepository _orderRepository;
    private readonly IReservationRepository _reservationRepository;
    private readonly IInventoryRepository _inventoryRepository;
    private readonly IAddressRepository _addressRepository;
    private readonly ICartRepository _cartRepository;
    private readonly AppDbContext _context;
    private readonly IMapper _mapper;

    public OrderService(
        IOrderRepository orderRepository,
        IReservationRepository reservationRepository,
        IInventoryRepository inventoryRepository,
        IAddressRepository addressRepository,
        ICartRepository cartRepository,
        AppDbContext context,
        IMapper mapper)
    {
        _orderRepository = orderRepository;
        _reservationRepository = reservationRepository;
        _inventoryRepository = inventoryRepository;
        _addressRepository = addressRepository;
        _cartRepository = cartRepository;
        _context = context;
        _mapper = mapper;
    }

    public async Task<OrderDetailsDto> ConfirmOrderAsync(string userId, ConfirmOrderDto dto, CancellationToken cancellationToken = default)
    {
        var reservation = await _reservationRepository.GetByIdAsync(dto.ReservationId, cancellationToken)
            ?? throw new NotFoundException($"Reservation {dto.ReservationId} was not found.");

        if (reservation.UserId != userId)
        {
            throw new UnauthorizedResourceException("You do not have permission to confirm this reservation.");
        }

        if (reservation.Status != ReservationStatus.Active)
        {
            throw new ConflictException($"Reservation {dto.ReservationId} is already '{reservation.Status}' and cannot be converted.");
        }

        if (reservation.ExpiresAt.HasValue && reservation.ExpiresAt.Value <= DateTime.UtcNow)
        {
            throw new ReservationExpiredException("Reservation has expired. Please restart checkout.");
        }

        var address = await _addressRepository.GetByIdAsync(dto.AddressId, cancellationToken)
            ?? throw new NotFoundException($"Address {dto.AddressId} was not found.");

        if (address.UserId != userId)
        {
            throw new UnauthorizedResourceException("You cannot use an address belonging to another user.");
        }

        var variantIds = reservation.Items.Select(i => i.VariantId).ToList();
        var variants = await _context.ProductVariants
            .AsNoTracking()
            .Include(v => v.Product)
            .Include(v => v.VariantOptionValues)
                .ThenInclude(vov => vov.ProductOptionValue)
                    .ThenInclude(pov => pov.ProductOption)
            .Where(v => variantIds.Contains(v.Id))
            .ToDictionaryAsync(v => v.Id, cancellationToken);

        var orderItems = new List<OrderItem>();
        foreach (var resItem in reservation.Items)
        {
            if (!variants.TryGetValue(resItem.VariantId, out var variant) || !variant.IsActive || !variant.Product.IsActive)
            {
                throw new BusinessRuleException($"Variant {resItem.VariantId} is no longer available.");
            }

            var optionDesc = string.Join(" / ", variant.VariantOptionValues
                .OrderBy(v => v.ProductOptionValue.ProductOption.DisplayOrder)
                .Select(v => $"{v.ProductOptionValue.ProductOption.Name}: {v.ProductOptionValue.Value}"));

            orderItems.Add(new OrderItem
            {
                VariantId = variant.Id,
                ProductName = variant.Product.Name,
                SKU = variant.SKU,
                VariantDescription = string.IsNullOrEmpty(optionDesc) ? null : optionDesc,
                UnitPrice = variant.Price,
                Quantity = resItem.Quantity,
                TotalPrice = variant.Price * resItem.Quantity
            });
        }

        var subTotal = orderItems.Sum(i => i.TotalPrice);
        var shippingCost = subTotal >= FreeShippingThreshold ? 0m : StandardShippingCost;
        var totalAmount = subTotal + shippingCost;
        var now = DateTime.UtcNow;

        await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);

        var order = new Order
        {
            OrderNumber = GenerateOrderNumber(now),
            UserId = userId,
            ReservationId = reservation.Id,
            Status = OrderStatus.Confirmed,
            PaymentMethod = PaymentMethod.CashOnDelivery,
            PaymentStatus = PaymentStatus.Pending,
            SubTotal = subTotal,
            ShippingCost = shippingCost,
            DiscountAmount = 0m,
            TotalAmount = totalAmount,
            CustomerNotes = dto.CustomerNotes,
            CreatedAt = now,
            OrderAddress = _mapper.Map<OrderAddress>(address),
            Items = orderItems,
            StatusHistory =
            {
                new OrderStatusHistory
                {
                    OldStatus = null,
                    NewStatus = OrderStatus.Confirmed,
                    ChangedByUserId = userId,
                    Notes = "Order confirmed (Cash on Delivery)",
                    CreatedAt = now
                }
            }
        };

        await _orderRepository.AddAsync(order, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);

        var converted = await _reservationRepository.ConvertAsync(reservation.Id, order.Id, now, cancellationToken);
        if (!converted)
        {
            throw new ConflictException("Reservation could not be converted because its status changed concurrently.");
        }

        var cart = await _cartRepository.GetByUserIdAsync(userId, cancellationToken);
        if (cart is not null)
        {
            await _cartRepository.ClearAsync(cart.Id, cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);

        return await GetOrderByIdAsync(order.Id, cancellationToken);
    }

    public async Task<PagedResult<OrderDto>> GetMyOrdersAsync(
        string userId,
        int pageNumber = 1,
        int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var (items, totalCount) = await _orderRepository.GetByUserIdAsync(userId, pageNumber, pageSize, cancellationToken);
        return new PagedResult<OrderDto>
        {
            Items = _mapper.Map<IReadOnlyList<OrderDto>>(items),
            PageNumber = pageNumber,
            PageSize = pageSize,
            TotalCount = totalCount
        };
    }

    public async Task<OrderDetailsDto> GetMyOrderDetailsAsync(string userId, long orderId, CancellationToken cancellationToken = default)
    {
        var order = await _orderRepository.GetWithDetailsAsync(orderId, cancellationToken)
            ?? throw new NotFoundException($"Order {orderId} was not found.");

        if (order.UserId != userId)
        {
            throw new UnauthorizedResourceException("You do not have permission to view this order.");
        }

        return _mapper.Map<OrderDetailsDto>(order);
    }

    public async Task<OrderDetailsDto> GetOrderByIdAsync(long orderId, CancellationToken cancellationToken = default)
    {
        var order = await _orderRepository.GetWithDetailsAsync(orderId, cancellationToken)
            ?? throw new NotFoundException($"Order {orderId} was not found.");

        return _mapper.Map<OrderDetailsDto>(order);
    }

    public async Task<PagedResult<OrderDto>> GetOrdersAsync(
        int pageNumber = 1,
        int pageSize = 20,
        OrderStatus? status = null,
        CancellationToken cancellationToken = default)
    {
        var (items, totalCount) = await _orderRepository.GetPagedAsync(pageNumber, pageSize, status, cancellationToken);
        return new PagedResult<OrderDto>
        {
            Items = _mapper.Map<IReadOnlyList<OrderDto>>(items),
            PageNumber = pageNumber,
            PageSize = pageSize,
            TotalCount = totalCount
        };
    }

    public async Task<OrderDetailsDto> CancelOrderAsync(
        long orderId,
        string actorUserId,
        bool isAdmin,
        string? reason = null,
        CancellationToken cancellationToken = default)
    {
        var order = await _orderRepository.GetWithDetailsAsync(orderId, cancellationToken)
            ?? throw new NotFoundException($"Order {orderId} was not found.");

        if (!isAdmin && order.UserId != actorUserId)
        {
            throw new UnauthorizedResourceException("You do not have permission to cancel this order.");
        }

        if (!AllowedTransitions.TryGetValue(order.Status, out var allowed) || !allowed.Contains(OrderStatus.Cancelled))
        {
            throw new BusinessRuleException($"Order in status '{order.Status}' cannot be cancelled.");
        }

        await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);

        foreach (var item in order.Items)
        {
            if (item.VariantId.HasValue)
            {
                var released = await _inventoryRepository.ReleaseReservedStockAsync(
                    item.VariantId.Value,
                    item.Quantity,
                    cancellationToken);

                if (!released)
                {
                    throw new ConflictException($"Failed to release reserved stock for SKU '{item.SKU}'.");
                }
            }
        }

        await _orderRepository.UpdateStatusAsync(order.Id, OrderStatus.Cancelled, cancellationToken);

        await _orderRepository.AddStatusHistoryAsync(new OrderStatusHistory
        {
            OrderId = order.Id,
            OldStatus = order.Status,
            NewStatus = OrderStatus.Cancelled,
            ChangedByUserId = actorUserId,
            Notes = string.IsNullOrWhiteSpace(reason) ? "Order cancelled" : reason,
            CreatedAt = DateTime.UtcNow
        }, cancellationToken);

        await _context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return await GetOrderByIdAsync(order.Id, cancellationToken);
    }

    public async Task<OrderDetailsDto> ChangeOrderStatusAsync(
        long orderId,
        UpdateOrderStatusDto dto,
        string adminUserId,
        CancellationToken cancellationToken = default)
    {
        if (dto.NewStatus == OrderStatus.Cancelled)
        {
            return await CancelOrderAsync(orderId, adminUserId, isAdmin: true, dto.Notes, cancellationToken);
        }

        var order = await _orderRepository.GetWithDetailsAsync(orderId, cancellationToken)
            ?? throw new NotFoundException($"Order {orderId} was not found.");

        if (!AllowedTransitions.TryGetValue(order.Status, out var allowed) || !allowed.Contains(dto.NewStatus))
        {
            throw new BusinessRuleException($"Transition from '{order.Status}' to '{dto.NewStatus}' is not allowed.");
        }

        await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);

        if (dto.NewStatus == OrderStatus.Delivered)
        {
            foreach (var item in order.Items)
            {
                if (item.VariantId.HasValue)
                {
                    var completed = await _inventoryRepository.CompleteSaleAsync(
                        item.VariantId.Value,
                        item.Quantity,
                        order.Id,
                        adminUserId,
                        cancellationToken);

                    if (!completed)
                    {
                        throw new ConflictException($"Failed to complete sale inventory deduction for SKU '{item.SKU}'.");
                    }
                }
            }

            await _context.Orders
                .Where(o => o.Id == order.Id)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(o => o.Status, OrderStatus.Delivered)
                    .SetProperty(o => o.PaymentStatus, PaymentStatus.Paid)
                    .SetProperty(o => o.UpdatedAt, DateTime.UtcNow),
                    cancellationToken);
        }
        else
        {
            await _orderRepository.UpdateStatusAsync(order.Id, dto.NewStatus, cancellationToken);
        }

        await _orderRepository.AddStatusHistoryAsync(new OrderStatusHistory
        {
            OrderId = order.Id,
            OldStatus = order.Status,
            NewStatus = dto.NewStatus,
            ChangedByUserId = adminUserId,
            Notes = dto.Notes,
            CreatedAt = DateTime.UtcNow
        }, cancellationToken);

        await _context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return await GetOrderByIdAsync(order.Id, cancellationToken);
    }

    private static string GenerateOrderNumber(DateTime utcNow)
    {
        var suffix = Guid.NewGuid().ToString("N")[..6].ToUpperInvariant();
        return $"ORD-{utcNow:yyyyMMdd}-{suffix}";
    }
}
