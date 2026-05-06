using OrderProcessingService.Domain.Models;

namespace OrderProcessingService.Application.DTOs;

public sealed record CreateOrderRequest(
    string CustomerId,
    List<OrderItemRequest> Items
);

public sealed record OrderItemRequest(
    string ProductId,
    int Quantity
);

public sealed record UpdateOrderStatusRequest(
    OrderStatus NewStatus
);

public sealed record OrderResponse(
    string Id,
    string CustomerId,
    List<OrderItemResponse> Items,
    decimal TotalAmount,
    string Status,
    DateTime CreatedAt,
    DateTime UpdatedAt
);

public sealed record OrderItemResponse(
    string ProductId,
    string ProductName,
    int Quantity,
    decimal UnitPrice,
    decimal Subtotal
);

public sealed record ProductResponse(
    string Id,
    string Name,
    string Description,
    decimal Price,
    int StockQuantity,
    string Category
);