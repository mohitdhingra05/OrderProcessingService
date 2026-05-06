using OrderProcessingService.Application.Common;
using OrderProcessingService.Application.DTOs;
using OrderProcessingService.Domain.Events;
using OrderProcessingService.Domain.Models;
using OrderProcessingService.Infrastructure.Caching;
using OrderProcessingService.Infrastructure.Messaging;
using OrderProcessingService.Infrastructure.Persistence;

namespace OrderProcessingService.Application.Services;

public sealed class OrderService : IOrderService
{
    private readonly IOrderRepository _orderRepository;
    private readonly IProductRepository _productRepository;
    private readonly IMessagePublisher _messagePublisher;
    private readonly ICacheService _cacheService;
    private readonly ILogger<OrderService> _logger;

    public OrderService(
        IOrderRepository orderRepository,
        IProductRepository productRepository,
        IMessagePublisher messagePublisher,
        ICacheService cacheService,
        ILogger<OrderService> logger)
    {
        _orderRepository = orderRepository;
        _productRepository = productRepository;
        _messagePublisher = messagePublisher;
        _cacheService = cacheService;
        _logger = logger;
    }

    public async Task<Result<OrderResponse>> CreateOrderAsync(
        CreateOrderRequest request, CancellationToken ct = default)
    {
        // ── Input validation ─────────────────────────────────────────────────
        if (string.IsNullOrWhiteSpace(request.CustomerId))
            return Result<OrderResponse>.Fail("CustomerId is required.");

        if (request.Items is null || request.Items.Count == 0)
            return Result<OrderResponse>.Fail("Order must contain at least one item.");

        if (request.Items.Any(i => i.Quantity <= 0))
            return Result<OrderResponse>.Fail("All item quantities must be greater than zero.");

        if (request.Items.Any(i => string.IsNullOrWhiteSpace(i.ProductId)))
            return Result<OrderResponse>.Fail("All items must specify a valid ProductId.");

        // ── Atomic stock reservation ─────────────────────────────────────────
        var reservedItems = new List<OrderItem>();

        foreach (var itemRequest in request.Items)
        {
            var reserved = await _productRepository
                .TryReserveStockAsync(itemRequest.ProductId, itemRequest.Quantity, ct);

            if (!reserved)
            {
                await RollbackReservationsAsync(reservedItems, ct);
                return Result<OrderResponse>.Conflict(
                    $"Insufficient stock or product not found for ProductId '{itemRequest.ProductId}'.");
            }

            var product = await _productRepository.GetByIdAsync(itemRequest.ProductId, ct);
            if (product is null)
            {
                await RollbackReservationsAsync(reservedItems, ct);
                return Result<OrderResponse>.NotFound(
                    $"Product '{itemRequest.ProductId}' not found.");
            }

            reservedItems.Add(new OrderItem
            {
                ProductId = product.Id,
                ProductName = product.Name,
                Quantity = itemRequest.Quantity,
                UnitPrice = product.Price
            });

            await _cacheService.RemoveAsync(CacheKeys.Product(product.Id), ct);
        }

        await _cacheService.RemoveAsync(CacheKeys.AllProducts, ct);

        // ── Persist order ────────────────────────────────────────────────────
        var order = new Order
        {
            CustomerId = request.CustomerId,
            Items = reservedItems,
            TotalAmount = reservedItems.Sum(i => i.Subtotal),
            Status = OrderStatus.Pending
        };

        await _orderRepository.InsertAsync(order, ct);

        // ── Publish event ────────────────────────────────────────────────────
        var orderCreatedEvent = new OrderCreatedEvent(
            OrderId: order.Id,
            CustomerId: order.CustomerId,
            TotalAmount: order.TotalAmount,
            ItemCount: order.Items.Count,
            Items: order.Items.Select(i => new OrderCreatedEventItem(
                i.ProductId, i.ProductName, i.Quantity, i.UnitPrice)).ToList(),
            OccurredAt: order.CreatedAt
        );

        await _messagePublisher.PublishAsync(orderCreatedEvent, ct);

        _logger.LogInformation(
            "Order {OrderId} created for customer {CustomerId} — total {Total:C}",
            order.Id, order.CustomerId, order.TotalAmount);

        return Result<OrderResponse>.Ok(MapToResponse(order));
    }

    public async Task<Result<OrderResponse>> GetOrderByIdAsync(
        string id, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(id))
            return Result<OrderResponse>.Fail("Order ID must not be empty.");

        var order = await _orderRepository.GetByIdAsync(id, ct);

        return order is null
            ? Result<OrderResponse>.NotFound($"Order '{id}' not found.")
            : Result<OrderResponse>.Ok(MapToResponse(order));
    }

    public async Task<Result<OrderResponse>> UpdateOrderStatusAsync(
        string id, UpdateOrderStatusRequest request, CancellationToken ct = default)
    {
        var order = await _orderRepository.GetByIdAsync(id, ct);
        if (order is null)
            return Result<OrderResponse>.NotFound($"Order '{id}' not found.");

        if (!OrderStatusTransition.IsValidTransition(order.Status, request.NewStatus))
        {
            var allowed = OrderStatusTransition.GetAllowedTransitions(order.Status);
            var allowedStr = allowed.Any()
                ? string.Join(", ", allowed)
                : "none (terminal state)";

            return Result<OrderResponse>.Fail(
                $"Cannot transition order from '{order.Status}' to '{request.NewStatus}'. " +
                $"Allowed transitions: [{allowedStr}].");
        }

        order.Status = request.NewStatus;
        order.UpdatedAt = DateTime.UtcNow;

        await _orderRepository.UpdateAsync(order, ct);

        _logger.LogInformation(
            "Order {OrderId} transitioned to {Status}", order.Id, order.Status);

        return Result<OrderResponse>.Ok(MapToResponse(order));
    }

    private async Task RollbackReservationsAsync(
        IEnumerable<OrderItem> items, CancellationToken ct)
    {
        foreach (var item in items)
        {
            await _productRepository.ReleaseStockAsync(item.ProductId, item.Quantity, ct);
            _logger.LogWarning(
                "Rolled back stock reservation: ProductId={ProductId}, Qty={Qty}",
                item.ProductId, item.Quantity);
        }
    }

    private static OrderResponse MapToResponse(Order order) => new(
        order.Id,
        order.CustomerId,
        order.Items.Select(i => new OrderItemResponse(
            i.ProductId, i.ProductName, i.Quantity, i.UnitPrice, i.Subtotal)).ToList(),
        order.TotalAmount,
        order.Status.ToString(),
        order.CreatedAt,
        order.UpdatedAt
    );
}