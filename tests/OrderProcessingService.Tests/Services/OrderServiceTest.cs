using Microsoft.Extensions.Logging;
using Moq;
using OrderProcessingService.Application.DTOs;
using OrderProcessingService.Application.Services;
using OrderProcessingService.Domain.Models;
using OrderProcessingService.Infrastructure.Caching;
using OrderProcessingService.Infrastructure.Messaging;
using OrderProcessingService.Infrastructure.Persistence;

namespace OrderProcessingService.Tests.Services;

public sealed class OrderServiceTests
{
    private readonly Mock<IOrderRepository> _orderRepoMock = new();
    private readonly Mock<IProductRepository> _productRepoMock = new();
    private readonly Mock<IMessagePublisher> _publisherMock = new();
    private readonly Mock<ICacheService> _cacheMock = new();
    private readonly Mock<ILogger<OrderService>> _loggerMock = new();

    private readonly OrderService _sut;

    public OrderServiceTests()
    {
        _cacheMock
            .Setup(c => c.RemoveAsync(It.IsAny<string>(), default))
            .Returns(Task.CompletedTask);

        _sut = new OrderService(
            _orderRepoMock.Object,
            _productRepoMock.Object,
            _publisherMock.Object,
            _cacheMock.Object,
            _loggerMock.Object);
    }

    [Fact]
    public async Task CreateOrder_WithValidRequest_ReturnsSuccessWithCorrectTotal()
    {
        var product = BuildProduct("prod1", "Laptop Pro", price: 1500m, stock: 10);
        SetupReserveStock("prod1", qty: 2, returns: true);
        SetupGetProduct("prod1", product);
        SetupInsertOrder();
        SetupPublish();

        var request = new CreateOrderRequest("cust-123",
            new List<OrderItemRequest> { new("prod1", 2) });

        var result = await _sut.CreateOrderAsync(request);

        Assert.True(result.IsSuccess);
        Assert.Equal("cust-123", result.Value!.CustomerId);
        Assert.Equal(3000m, result.Value.TotalAmount);
        Assert.Equal("Pending", result.Value.Status);
        Assert.Single(result.Value.Items);
    }

    [Fact]
    public async Task CreateOrder_WithEmptyCustomerId_ReturnsBadRequest()
    {
        var request = new CreateOrderRequest(
            string.Empty,
            new List<OrderItemRequest> { new("prod1", 1) });

        var result = await _sut.CreateOrderAsync(request);

        Assert.False(result.IsSuccess);
        Assert.Contains("CustomerId", result.Error);
    }

    [Fact]
    public async Task CreateOrder_WithEmptyItemList_ReturnsBadRequest()
    {
        var request = new CreateOrderRequest("cust-1", new List<OrderItemRequest>());

        var result = await _sut.CreateOrderAsync(request);

        Assert.False(result.IsSuccess);
        Assert.Contains("at least one item", result.Error);
    }

    [Fact]
    public async Task CreateOrder_WithZeroQuantity_ReturnsBadRequest()
    {
        var request = new CreateOrderRequest("cust-1",
            new List<OrderItemRequest> { new("prod1", 0) });

        var result = await _sut.CreateOrderAsync(request);

        Assert.False(result.IsSuccess);
        Assert.Contains("greater than zero", result.Error);
    }

    [Fact]
    public async Task CreateOrder_WithInsufficientStock_ReturnsConflict()
    {
        SetupReserveStock("prod1", qty: 99, returns: false);

        var request = new CreateOrderRequest("cust-1",
            new List<OrderItemRequest> { new("prod1", 99) });

        var result = await _sut.CreateOrderAsync(request);

        Assert.False(result.IsSuccess);
        Assert.Contains("Insufficient stock", result.Error);
    }

    [Fact]
    public async Task CreateOrder_WhenSecondItemOutOfStock_RollsBackFirstReservation()
    {
        var product1 = BuildProduct("prod1", "Item A", price: 10m, stock: 5);
        SetupReserveStock("prod1", qty: 1, returns: true);
        SetupGetProduct("prod1", product1);
        SetupReserveStock("prod2", qty: 1, returns: false);

        var request = new CreateOrderRequest("cust-1",
            new List<OrderItemRequest> { new("prod1", 1), new("prod2", 1) });

        var result = await _sut.CreateOrderAsync(request);

        Assert.False(result.IsSuccess);
        _productRepoMock.Verify(
            r => r.ReleaseStockAsync("prod1", 1, default), Times.Once,
            "Should roll back first product stock on partial failure");
    }

    [Fact]
    public async Task GetOrder_WithNonExistentId_ReturnsNotFound()
    {
        _orderRepoMock
            .Setup(r => r.GetByIdAsync("missing-id", default))
            .ReturnsAsync((Order?)null);

        var result = await _sut.GetOrderByIdAsync("missing-id");

        Assert.False(result.IsSuccess);
        Assert.Contains("not found", result.Error, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task GetOrder_WithValidId_ReturnsOrder()
    {
        var order = new Order { Id = "order-1", CustomerId = "cust-1", Status = OrderStatus.Pending };
        _orderRepoMock.Setup(r => r.GetByIdAsync("order-1", default)).ReturnsAsync(order);

        var result = await _sut.GetOrderByIdAsync("order-1");

        Assert.True(result.IsSuccess);
        Assert.Equal("order-1", result.Value!.Id);
    }

    [Fact]
    public async Task UpdateOrderStatus_PendingToConfirmed_Succeeds()
    {
        var order = new Order { Id = "order-1", Status = OrderStatus.Pending };
        _orderRepoMock.Setup(r => r.GetByIdAsync("order-1", default)).ReturnsAsync(order);
        _orderRepoMock.Setup(r => r.UpdateAsync(It.IsAny<Order>(), default)).Returns(Task.CompletedTask);

        var result = await _sut.UpdateOrderStatusAsync(
            "order-1", new UpdateOrderStatusRequest(OrderStatus.Confirmed));

        Assert.True(result.IsSuccess);
        Assert.Equal("Confirmed", result.Value!.Status);
    }

    [Fact]
    public async Task UpdateOrderStatus_BackwardTransition_ReturnsBadRequest()
    {
        var order = new Order { Id = "order-1", Status = OrderStatus.Shipped };
        _orderRepoMock.Setup(r => r.GetByIdAsync("order-1", default)).ReturnsAsync(order);

        var result = await _sut.UpdateOrderStatusAsync(
            "order-1", new UpdateOrderStatusRequest(OrderStatus.Pending));

        Assert.False(result.IsSuccess);
        Assert.Contains("Cannot transition", result.Error);
    }

    [Fact]
    public async Task UpdateOrderStatus_FromDelivered_ReturnsBadRequest()
    {
        var order = new Order { Id = "order-1", Status = OrderStatus.Delivered };
        _orderRepoMock.Setup(r => r.GetByIdAsync("order-1", default)).ReturnsAsync(order);

        var result = await _sut.UpdateOrderStatusAsync(
            "order-1", new UpdateOrderStatusRequest(OrderStatus.Cancelled));

        Assert.False(result.IsSuccess);
        Assert.Contains("terminal state", result.Error, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task CreateOrder_OnSuccess_PublishesOrderCreatedEvent()
    {
        var product = BuildProduct("prod1", "Keyboard", price: 50m, stock: 20);
        SetupReserveStock("prod1", qty: 1, returns: true);
        SetupGetProduct("prod1", product);
        SetupInsertOrder();
        SetupPublish();

        var request = new CreateOrderRequest("cust-1",
            new List<OrderItemRequest> { new("prod1", 1) });

        await _sut.CreateOrderAsync(request);

        _publisherMock.Verify(
            p => p.PublishAsync(It.IsAny<object>(), default),
            Times.Once,
            "OrderCreatedEvent should be published exactly once");
    }

    [Fact]
    public async Task CreateOrder_OnSuccess_InvalidatesProductCache()
    {
        var product = BuildProduct("prod1", "Monitor", price: 400m, stock: 5);
        SetupReserveStock("prod1", qty: 1, returns: true);
        SetupGetProduct("prod1", product);
        SetupInsertOrder();
        SetupPublish();

        var request = new CreateOrderRequest("cust-1",
            new List<OrderItemRequest> { new("prod1", 1) });

        await _sut.CreateOrderAsync(request);

        _cacheMock.Verify(
            c => c.RemoveAsync(It.IsAny<string>(), default),
            Times.AtLeastOnce,
            "Cache should be invalidated when stock is reserved");
    }

    private static Product BuildProduct(string id, string name, decimal price, int stock) =>
        new() { Id = id, Name = name, Price = price, StockQuantity = stock };

    private void SetupReserveStock(string productId, int qty, bool returns) =>
        _productRepoMock
            .Setup(r => r.TryReserveStockAsync(productId, qty, default))
            .ReturnsAsync(returns);

    private void SetupGetProduct(string productId, Product product) =>
        _productRepoMock
            .Setup(r => r.GetByIdAsync(productId, default))
            .ReturnsAsync(product);

    private void SetupInsertOrder() =>
        _orderRepoMock
            .Setup(r => r.InsertAsync(It.IsAny<Order>(), default))
            .Returns(Task.CompletedTask);

    private void SetupPublish() =>
        _publisherMock
            .Setup(p => p.PublishAsync(It.IsAny<object>(), default))
            .Returns(Task.CompletedTask);
}