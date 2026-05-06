using OrderProcessingService.Application.Common;
using OrderProcessingService.Application.DTOs;
using OrderProcessingService.Domain.Models;
using OrderProcessingService.Infrastructure.Caching;
using OrderProcessingService.Infrastructure.Persistence;

namespace OrderProcessingService.Application.Services;

public sealed class ProductService : IProductService
{
    private readonly IProductRepository _productRepository;
    private readonly ICacheService _cacheService;
    private readonly ILogger<ProductService> _logger;

    private static readonly TimeSpan CacheTtl = TimeSpan.FromMinutes(5);

    public ProductService(
        IProductRepository productRepository,
        ICacheService cacheService,
        ILogger<ProductService> logger)
    {
        _productRepository = productRepository;
        _cacheService = cacheService;
        _logger = logger;
    }

    public async Task<Result<List<ProductResponse>>> GetAllProductsAsync(
        CancellationToken ct = default)
    {
        var cached = await _cacheService.GetAsync<List<ProductResponse>>(CacheKeys.AllProducts, ct);
        if (cached is not null)
        {
            _logger.LogDebug("Cache HIT — all products");
            return Result<List<ProductResponse>>.Ok(cached);
        }

        var products = await _productRepository.GetAllAsync(ct);
        var response = products.Select(MapToResponse).ToList();

        await _cacheService.SetAsync(CacheKeys.AllProducts, response, CacheTtl, ct);

        return Result<List<ProductResponse>>.Ok(response);
    }

    public async Task<Result<ProductResponse>> GetProductByIdAsync(
        string id, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(id))
            return Result<ProductResponse>.Fail("Product ID must not be empty.");

        var cacheKey = CacheKeys.Product(id);
        var cached = await _cacheService.GetAsync<ProductResponse>(cacheKey, ct);
        if (cached is not null)
        {
            _logger.LogDebug("Cache HIT — product {ProductId}", id);
            return Result<ProductResponse>.Ok(cached);
        }

        var product = await _productRepository.GetByIdAsync(id, ct);
        if (product is null)
            return Result<ProductResponse>.NotFound($"Product '{id}' not found.");

        var response = MapToResponse(product);
        await _cacheService.SetAsync(cacheKey, response, CacheTtl, ct);

        return Result<ProductResponse>.Ok(response);
    }

    private static ProductResponse MapToResponse(Product p) =>
        new(p.Id, p.Name, p.Description, p.Price, p.StockQuantity, p.Category);
}