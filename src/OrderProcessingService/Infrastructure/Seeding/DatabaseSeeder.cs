using OrderProcessingService.Domain.Models;
using OrderProcessingService.Infrastructure.Persistence;

namespace OrderProcessingService.Infrastructure.Seeding;

public sealed class DatabaseSeeder
{
    private readonly IProductRepository _productRepository;
    private readonly ILogger<DatabaseSeeder> _logger;

    public DatabaseSeeder(IProductRepository productRepository, ILogger<DatabaseSeeder> logger)
    {
        _productRepository = productRepository;
        _logger = logger;
    }

    public async Task SeedAsync(CancellationToken ct = default)
    {
        var existing = await _productRepository.GetAllAsync(ct);

        if (existing.Count > 0)
        {
            _logger.LogInformation("Products already seeded ({Count} found). Skipping.", existing.Count);
            return;
        }

        var products = new List<Product>
        {
            new()
            {
                Name          = "Laptop Pro 15",
                Description   = "High-performance laptop with M3 chip",
                Price         = 1_499.99m,
                StockQuantity = 50,
                Category      = "Electronics"
            },
            new()
            {
                Name          = "Wireless Ergonomic Mouse",
                Description   = "Ergonomic wireless mouse with 90-day battery life",
                Price         = 29.99m,
                StockQuantity = 200,
                Category      = "Accessories"
            },
            new()
            {
                Name          = "Mechanical Keyboard TKL",
                Description   = "Tenkeyless mechanical keyboard with Cherry MX Brown switches",
                Price         = 89.99m,
                StockQuantity = 150,
                Category      = "Accessories"
            },
            new()
            {
                Name          = "4K IPS Monitor 27\"",
                Description   = "27-inch 4K IPS display with HDR400 and USB-C 65W PD",
                Price         = 399.99m,
                StockQuantity = 75,
                Category      = "Electronics"
            },
            new()
            {
                Name          = "USB-C 7-in-1 Hub",
                Description   = "USB-C hub: HDMI 4K, 3x USB-A, SD/microSD, 100W PD",
                Price         = 49.99m,
                StockQuantity = 300,
                Category      = "Accessories"
            },
        };

        await _productRepository.InsertManyAsync(products, ct);
        _logger.LogInformation("Seeded {Count} products successfully.", products.Count);
    }
}