using MongoDB.Driver;
using OrderProcessingService.Domain.Models;

namespace OrderProcessingService.Infrastructure.Persistence;

public sealed class OrderRepository : IOrderRepository
{
    private readonly IMongoCollection<Order> _collection;

    public OrderRepository(MongoDbContext context, MongoDbSettings settings)
    {
        _collection = context.GetCollection<Order>(settings.OrdersCollection);
    }

    public Task InsertAsync(Order order, CancellationToken ct = default) =>
        _collection.InsertOneAsync(order, cancellationToken: ct);

    public async Task<Order?> GetByIdAsync(string id, CancellationToken ct = default)
    {
        var cursor = await _collection.FindAsync(
            o => o.Id == id, cancellationToken: ct);
        return await cursor.FirstOrDefaultAsync(ct);
    }

    public Task UpdateAsync(Order order, CancellationToken ct = default)
    {
        var filter = Builders<Order>.Filter.Eq(o => o.Id, order.Id);
        return _collection.ReplaceOneAsync(filter, order, cancellationToken: ct);
    }
}