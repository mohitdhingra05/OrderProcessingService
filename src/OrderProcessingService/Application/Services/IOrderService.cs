using OrderProcessingService.Application.Common;
using OrderProcessingService.Application.DTOs;

namespace OrderProcessingService.Application.Services
{
    public interface IOrderService
    {
        Task<Result<OrderResponse>> CreateOrderAsync(CreateOrderRequest request, CancellationToken ct = default);
        Task<Result<OrderResponse>> GetOrderByIdAsync(string id, CancellationToken ct = default);
        Task<Result<OrderResponse>> UpdateOrderStatusAsync(string id, UpdateOrderStatusRequest request, CancellationToken ct = default);
    }
}
