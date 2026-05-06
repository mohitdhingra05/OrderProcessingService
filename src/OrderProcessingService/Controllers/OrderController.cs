using Microsoft.AspNetCore.Mvc;
using OrderProcessingService.Application.Common;
using OrderProcessingService.Application.DTOs;
using OrderProcessingService.Application.Services;

namespace OrderProcessingService.Controllers;

[ApiController]
[Route("api/orders")]
[Produces("application/json")]
public sealed class OrdersController : ControllerBase
{
    private readonly IOrderService _orderService;

    public OrdersController(IOrderService orderService) =>
        _orderService = orderService;

    [HttpPost]
    [ProducesResponseType(typeof(OrderResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CreateOrder(
        [FromBody] CreateOrderRequest request, CancellationToken ct)
    {
        var result = await _orderService.CreateOrderAsync(request, ct);
        return result.IsSuccess
            ? CreatedAtAction(nameof(GetOrder), new { id = result.Value!.Id }, result.Value)
            : MapError(result.ErrorType, result.Error!);
    }

    [HttpGet("{id}")]
    [ProducesResponseType(typeof(OrderResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetOrder(string id, CancellationToken ct)
    {
        var result = await _orderService.GetOrderByIdAsync(id, ct);
        return result.IsSuccess
            ? Ok(result.Value)
            : MapError(result.ErrorType, result.Error!);
    }

    [HttpPatch("{id}/status")]
    [ProducesResponseType(typeof(OrderResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateOrderStatus(
        string id, [FromBody] UpdateOrderStatusRequest request, CancellationToken ct)
    {
        var result = await _orderService.UpdateOrderStatusAsync(id, request, ct);
        return result.IsSuccess
            ? Ok(result.Value)
            : MapError(result.ErrorType, result.Error!);
    }

    private IActionResult MapError(ResultErrorType errorType, string message) => errorType switch
    {
        ResultErrorType.NotFound => NotFound(new ErrorResponse(message)),
        ResultErrorType.Conflict => Conflict(new ErrorResponse(message)),
        ResultErrorType.BadRequest => BadRequest(new ErrorResponse(message)),
        _ => StatusCode(500, new ErrorResponse(message))
    };
}

public sealed record ErrorResponse(string Error);