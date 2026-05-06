using OrderProcessingService.Domain.Models;

namespace OrderProcessingService.Tests.Domain;

public sealed class OrderStatusTransitionTests
{
    [Theory]
    [InlineData(OrderStatus.Pending, OrderStatus.Confirmed)]
    [InlineData(OrderStatus.Confirmed, OrderStatus.Processing)]
    [InlineData(OrderStatus.Processing, OrderStatus.Shipped)]
    [InlineData(OrderStatus.Shipped, OrderStatus.Delivered)]
    public void IsValidTransition_ForwardHappyPath_ReturnsTrue(OrderStatus from, OrderStatus to)
    {
        Assert.True(OrderStatusTransition.IsValidTransition(from, to));
    }

    [Theory]
    [InlineData(OrderStatus.Pending)]
    [InlineData(OrderStatus.Confirmed)]
    [InlineData(OrderStatus.Processing)]
    public void IsValidTransition_CancellationFromEarlyStates_ReturnsTrue(OrderStatus from)
    {
        Assert.True(OrderStatusTransition.IsValidTransition(from, OrderStatus.Cancelled));
    }

    [Theory]
    [InlineData(OrderStatus.Shipped)]
    [InlineData(OrderStatus.Delivered)]
    [InlineData(OrderStatus.Cancelled)]
    public void IsValidTransition_CancellationFromLateOrTerminalState_ReturnsFalse(OrderStatus from)
    {
        Assert.False(OrderStatusTransition.IsValidTransition(from, OrderStatus.Cancelled));
    }

    [Theory]
    [InlineData(OrderStatus.Pending, OrderStatus.Processing)]
    [InlineData(OrderStatus.Pending, OrderStatus.Shipped)]
    [InlineData(OrderStatus.Pending, OrderStatus.Delivered)]
    [InlineData(OrderStatus.Confirmed, OrderStatus.Shipped)]
    [InlineData(OrderStatus.Confirmed, OrderStatus.Delivered)]
    [InlineData(OrderStatus.Processing, OrderStatus.Delivered)]
    public void IsValidTransition_SkippingStates_ReturnsFalse(OrderStatus from, OrderStatus to)
    {
        Assert.False(OrderStatusTransition.IsValidTransition(from, to));
    }

    [Theory]
    [InlineData(OrderStatus.Confirmed, OrderStatus.Pending)]
    [InlineData(OrderStatus.Processing, OrderStatus.Confirmed)]
    [InlineData(OrderStatus.Shipped, OrderStatus.Processing)]
    [InlineData(OrderStatus.Delivered, OrderStatus.Shipped)]
    public void IsValidTransition_BackwardTransition_ReturnsFalse(OrderStatus from, OrderStatus to)
    {
        Assert.False(OrderStatusTransition.IsValidTransition(from, to));
    }

    [Theory]
    [InlineData(OrderStatus.Pending)]
    [InlineData(OrderStatus.Confirmed)]
    [InlineData(OrderStatus.Processing)]
    [InlineData(OrderStatus.Shipped)]
    [InlineData(OrderStatus.Cancelled)]
    public void IsValidTransition_FromDelivered_AlwaysReturnsFalse(OrderStatus to)
    {
        Assert.False(OrderStatusTransition.IsValidTransition(OrderStatus.Delivered, to));
    }

    [Theory]
    [InlineData(OrderStatus.Pending)]
    [InlineData(OrderStatus.Confirmed)]
    [InlineData(OrderStatus.Processing)]
    [InlineData(OrderStatus.Shipped)]
    [InlineData(OrderStatus.Delivered)]
    public void IsValidTransition_FromCancelled_AlwaysReturnsFalse(OrderStatus to)
    {
        Assert.False(OrderStatusTransition.IsValidTransition(OrderStatus.Cancelled, to));
    }

    [Fact]
    public void GetAllowedTransitions_Pending_ReturnsTwoOptions()
    {
        var allowed = OrderStatusTransition.GetAllowedTransitions(OrderStatus.Pending);
        Assert.Contains(OrderStatus.Confirmed, allowed);
        Assert.Contains(OrderStatus.Cancelled, allowed);
        Assert.Equal(2, allowed.Count);
    }

    [Fact]
    public void GetAllowedTransitions_Delivered_ReturnsEmpty()
    {
        var allowed = OrderStatusTransition.GetAllowedTransitions(OrderStatus.Delivered);
        Assert.Empty(allowed);
    }

    [Fact]
    public void GetAllowedTransitions_Cancelled_ReturnsEmpty()
    {
        var allowed = OrderStatusTransition.GetAllowedTransitions(OrderStatus.Cancelled);
        Assert.Empty(allowed);
    }
}