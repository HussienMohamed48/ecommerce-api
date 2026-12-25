using System.ComponentModel.DataAnnotations;

namespace EcommerceApi.Dtos;

public record AddCartItemRequest(
    [Range(1, int.MaxValue)] int ProductId,
    [Range(1, 99)] int Quantity = 1);

public record UpdateCartItemRequest([Range(1, 99)] int Quantity);

public record CartItemResponse(int Id, int ProductId, string ProductName, decimal UnitPrice, int Quantity, decimal LineTotal, string ImageUrl, int StockAvailable);

public record CartResponse(IReadOnlyList<CartItemResponse> Items, decimal Subtotal, decimal Shipping, decimal Total, int ItemCount);
