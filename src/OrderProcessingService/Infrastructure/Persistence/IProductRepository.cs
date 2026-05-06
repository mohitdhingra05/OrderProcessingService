using OrderProcessingService.Domain.Models;

namespace OrderProcessingService.Infrastructure.Persistence
{
    public interface IProductRepository
    {
        Task<List<Product>> GetAllAsync(CancellationToken ct = default);
        Task<Product?> GetByIdAsync(string id, CancellationToken ct = default);
        Task<bool> TryReserveStockAsync(string productId, int quantity, CancellationToken ct = default);
        Task ReleaseStockAsync(string productId, int quantity, CancellationToken ct = default);
        Task InsertManyAsync(IEnumerable<Product> products, CancellationToken ct = default);
    }
}
