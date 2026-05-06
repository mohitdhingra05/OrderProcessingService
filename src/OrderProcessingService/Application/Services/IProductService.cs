using OrderProcessingService.Application.Common;
using OrderProcessingService.Application.DTOs;

namespace OrderProcessingService.Application.Services
{
    public interface IProductService
    {
        Task<Result<List<ProductResponse>>> GetAllProductsAsync(CancellationToken ct = default);
        Task<Result<ProductResponse>> GetProductByIdAsync(string id, CancellationToken ct = default);
    }
}
