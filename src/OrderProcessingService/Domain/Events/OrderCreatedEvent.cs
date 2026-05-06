namespace OrderProcessingService.Domain.Events;

public sealed record OrderCreatedEvent(
    string OrderId,
    string CustomerId,
    decimal TotalAmount,
    int ItemCount,
    IReadOnlyList<OrderCreatedEventItem> Items,
    DateTime OccurredAt
);

public sealed record OrderCreatedEventItem(
    string ProductId,
    string ProductName,
    int Quantity,
    decimal UnitPrice
);