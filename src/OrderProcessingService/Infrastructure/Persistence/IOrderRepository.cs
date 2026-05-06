using OrderProcessingService.Domain.Models;

namespace OrderProcessingService.Infrastructure.Persistence
{
    public interface IOrderRepository
    {
        Task InsertAsync(Order order, CancellationToken ct = default);
        Task<Order?> GetByIdAsync(string id, CancellationToken ct = default);
        Task UpdateAsync(Order order, CancellationToken ct = default);
    }
}
