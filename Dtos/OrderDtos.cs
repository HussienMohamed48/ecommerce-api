using System.ComponentModel.DataAnnotations;

namespace EcommerceApi.Dtos;

public record CreateOrderRequest(
    [Required, MinLength(10), MaxLength(300)] string ShippingAddress,
    [MaxLength(500)] string? Notes);

public record UpdateOrderStatusRequest([Required] string Status);

public record OrderItemResponse(int ProductId, string ProductName, decimal UnitPrice, int Quantity, decimal LineTotal);

public record OrderResponse(
    int Id,
    string Status,
    decimal Subtotal,
    decimal Shipping,
    decimal Total,
    string ShippingAddress,
    string? Notes,
    DateTime CreatedAt,
    IReadOnlyList<OrderItemResponse> Items);
