using System.Security.Claims;
using EcommerceApi.Data;
using EcommerceApi.Dtos;
using EcommerceApi.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EcommerceApi.Controllers;

/// <summary>Checkout and order history. Customers see only their own orders.</summary>
[ApiController]
[Route("api/orders")]
[Authorize]
[Produces("application/json")]
public class OrdersController : ControllerBase
{
    private const decimal FreeShippingThreshold = 2000m;
    private const decimal FlatShipping = 60m;

    private readonly AppDbContext _db;

    public OrdersController(AppDbContext db)
    {
        _db = db;
    }

    private int CurrentUserId => int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
    private bool IsAdmin => User.IsInRole(Roles.Admin);

    /// <summary>Lists the caller's orders, newest first. Administrators see every order.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(IEnumerable<OrderResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<OrderResponse>>> GetAll()
    {
        var query = _db.Orders.AsNoTracking().Include(o => o.Items).AsQueryable();
        if (!IsAdmin)
        {
            var userId = CurrentUserId;
            query = query.Where(o => o.UserId == userId);
        }

        var orders = await query.OrderByDescending(o => o.CreatedAt).ToListAsync();
        return Ok(orders.Select(ToResponse));
    }

    /// <summary>Gets one order. A customer can only read their own.</summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(OrderResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<OrderResponse>> GetById(int id)
    {
        var order = await _db.Orders.AsNoTracking().Include(o => o.Items)
            .SingleOrDefaultAsync(o => o.Id == id && (IsAdmin || o.UserId == CurrentUserId));

        return order is null ? NotFound() : Ok(ToResponse(order));
    }

    /// <summary>Turns the caller's cart into an order and reduces stock.</summary>
    /// <response code="201">Order placed.</response>
    /// <response code="409">The cart is empty, or a line no longer has enough stock.</response>
    [HttpPost]
    [ProducesResponseType(typeof(OrderResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<OrderResponse>> Create(CreateOrderRequest request)
    {
        var userId = CurrentUserId;
        var cart = await _db.CartItems.Include(c => c.Product)
            .Where(c => c.UserId == userId)
            .ToListAsync();

        if (cart.Count == 0)
        {
            return Problem(statusCode: StatusCodes.Status409Conflict, title: "Cart is empty", detail: "Add at least one product before checking out.");
        }

        foreach (var line in cart)
        {
            if (line.Product is null || line.Product.IsDeleted)
            {
                return Problem(statusCode: StatusCodes.Status409Conflict, title: "Product unavailable", detail: $"A product in your cart is no longer sold. Remove it and try again.");
            }

            if (line.Quantity > line.Product.Stock)
            {
                return Problem(statusCode: StatusCodes.Status409Conflict, title: "Not enough stock",
                    detail: $"{line.Product.Name}: {line.Product.Stock} left, {line.Quantity} requested.");
            }
        }

        var subtotal = Math.Round(cart.Sum(c => c.Product!.Price * c.Quantity), 2);
        var shipping = subtotal >= FreeShippingThreshold ? 0m : FlatShipping;

        var order = new Order
        {
            UserId = userId,
            Status = OrderStatus.Pending,
            Subtotal = subtotal,
            Shipping = shipping,
            Total = Math.Round(subtotal + shipping, 2),
            ShippingAddress = request.ShippingAddress.Trim(),
            Notes = request.Notes?.Trim(),
            Items = cart.Select(c => new OrderItem
            {
                ProductId = c.ProductId,
                ProductName = c.Product!.Name,
                UnitPrice = c.Product.Price,
                Quantity = c.Quantity
            }).ToList()
        };

        foreach (var line in cart)
        {
            line.Product!.Stock -= line.Quantity;
        }

        _db.Orders.Add(order);
        _db.CartItems.RemoveRange(cart);
        await _db.SaveChangesAsync();

        return CreatedAtAction(nameof(GetById), new { id = order.Id }, ToResponse(order));
    }

    /// <summary>Moves an order through its stages. Administrator only.</summary>
    /// <remarks>Allowed values: Pending, Paid, Shipped, Delivered, Cancelled.</remarks>
    [HttpPatch("{id:int}/status")]
    [Authorize(Roles = Roles.Admin)]
    [ProducesResponseType(typeof(OrderResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<OrderResponse>> UpdateStatus(int id, UpdateOrderStatusRequest request)
    {
        var order = await _db.Orders.Include(o => o.Items).SingleOrDefaultAsync(o => o.Id == id);
        if (order is null)
        {
            return NotFound();
        }

        if (!Enum.TryParse<OrderStatus>(request.Status, ignoreCase: true, out var status))
        {
            return Problem(statusCode: StatusCodes.Status400BadRequest, title: "Unknown status",
                detail: $"'{request.Status}' is not a status. Use {string.Join(", ", Enum.GetNames<OrderStatus>())}.");
        }

        order.Status = status;
        order.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        return Ok(ToResponse(order));
    }

    private static OrderResponse ToResponse(Order order) => new(
        order.Id,
        order.Status.ToString(),
        order.Subtotal,
        order.Shipping,
        order.Total,
        order.ShippingAddress,
        order.Notes,
        order.CreatedAt,
        order.Items.Select(i => new OrderItemResponse(i.ProductId, i.ProductName, i.UnitPrice, i.Quantity, Math.Round(i.UnitPrice * i.Quantity, 2))).ToList());
}
