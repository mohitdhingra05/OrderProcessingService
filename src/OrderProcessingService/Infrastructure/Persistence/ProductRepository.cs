using MongoDB.Driver;
using OrderProcessingService.Domain.Models;

namespace OrderProcessingService.Infrastructure.Persistence;

public sealed class ProductRepository : IProductRepository
{
    private readonly IMongoCollection<Product> _collection;

    public ProductRepository(MongoDbContext context, MongoDbSettings settings)
    {
        _collection = context.GetCollection<Product>(settings.ProductsCollection);
    }

    public async Task<List<Product>> GetAllAsync(CancellationToken ct = default)
    {
        var cursor = await _collection.FindAsync(_ => true, cancellationToken: ct);
        return await cursor.ToListAsync(ct);
    }

    public async Task<Product?> GetByIdAsync(string id, CancellationToken ct = default)
    {
        var cursor = await _collection.FindAsync(p => p.Id == id, cancellationToken: ct);
        return await cursor.FirstOrDefaultAsync(ct);
    }

    public async Task<bool> TryReserveStockAsync(
        string productId, int quantity, CancellationToken ct = default)
    {
        var filter = Builders<Product>.Filter.And(
            Builders<Product>.Filter.Eq(p => p.Id, productId),
            Builders<Product>.Filter.Gte(p => p.StockQuantity, quantity)
        );

        var update = Builders<Product>.Update
            .Inc(p => p.StockQuantity, -quantity);

        var result = await _collection.FindOneAndUpdateAsync(
            filter, update, cancellationToken: ct);

        return result is not null;
    }

    public Task ReleaseStockAsync(string productId, int quantity, CancellationToken ct = default)
    {
        var filter = Builders<Product>.Filter.Eq(p => p.Id, productId);
        var update = Builders<Product>.Update.Inc(p => p.StockQuantity, quantity);
        return _collection.UpdateOneAsync(filter, update, cancellationToken: ct);
    }

    public Task InsertManyAsync(IEnumerable<Product> products, CancellationToken ct = default) =>
        _collection.InsertManyAsync(products, cancellationToken: ct);
}