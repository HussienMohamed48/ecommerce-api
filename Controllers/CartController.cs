using System.Security.Claims;
using EcommerceApi.Data;
using EcommerceApi.Dtos;
using EcommerceApi.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EcommerceApi.Controllers;

/// <summary>The signed-in customer's cart. Every row is scoped to the caller.</summary>
[ApiController]
[Route("api/cart")]
[Authorize]
[Produces("application/json")]
public class CartController : ControllerBase
{
    private const decimal FreeShippingThreshold = 2000m;
    private const decimal FlatShipping = 60m;

    private readonly AppDbContext _db;

    public CartController(AppDbContext db)
    {
        _db = db;
    }

    private int CurrentUserId => int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);

    /// <summary>Returns the caller's cart with a subtotal, shipping and total.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(CartResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<CartResponse>> Get()
    {
        return Ok(await BuildCart(CurrentUserId));
    }

    /// <summary>Adds a product to the cart, or increases the quantity if it is already there.</summary>
    [HttpPost("items")]
    [ProducesResponseType(typeof(CartResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<CartResponse>> AddItem(AddCartItemRequest request)
    {
        var userId = CurrentUserId;
        var product = await _db.Products.SingleOrDefaultAsync(p => p.Id == request.ProductId && !p.IsDeleted);
        if (product is null)
        {
            return Problem(statusCode: StatusCodes.Status404NotFound, title: "Product not found", detail: $"No product with id {request.ProductId}.");
        }

        var item = await _db.CartItems.SingleOrDefaultAsync(c => c.UserId == userId && c.ProductId == request.ProductId);
        var wanted = (item?.Quantity ?? 0) + request.Quantity;

        if (wanted > product.Stock)
        {
            return Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: "Not enough stock",
                detail: $"Only {product.Stock} left of {product.Name}.");
        }

        if (item is null)
        {
            _db.CartItems.Add(new CartItem { UserId = userId, ProductId = product.Id, Quantity = request.Quantity });
        }
        else
        {
            item.Quantity = wanted;
        }

        await _db.SaveChangesAsync();
        return Ok(await BuildCart(userId));
    }

    /// <summary>Sets the quantity of one cart line.</summary>
    [HttpPatch("items/{id:int}")]
    [ProducesResponseType(typeof(CartResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CartResponse>> UpdateItem(int id, UpdateCartItemRequest request)
    {
        var userId = CurrentUserId;
        var item = await _db.CartItems.Include(c => c.Product)
            .SingleOrDefaultAsync(c => c.Id == id && c.UserId == userId);

        if (item is null)
        {
            return NotFound();
        }

        if (request.Quantity > (item.Product?.Stock ?? 0))
        {
            return Problem(statusCode: StatusCodes.Status409Conflict, title: "Not enough stock",
                detail: $"Only {item.Product?.Stock} left of {item.Product?.Name}.");
        }

        item.Quantity = request.Quantity;
        await _db.SaveChangesAsync();
        return Ok(await BuildCart(userId));
    }

    /// <summary>Removes one line from the cart.</summary>
    [HttpDelete("items/{id:int}")]
    [ProducesResponseType(typeof(CartResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CartResponse>> RemoveItem(int id)
    {
        var userId = CurrentUserId;
        var item = await _db.CartItems.SingleOrDefaultAsync(c => c.Id == id && c.UserId == userId);
        if (item is null)
        {
            return NotFound();
        }

        _db.CartItems.Remove(item);
        await _db.SaveChangesAsync();
        return Ok(await BuildCart(userId));
    }

    /// <summary>Empties the cart.</summary>
    [HttpDelete]
    [ProducesResponseType(typeof(CartResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<CartResponse>> Clear()
    {
        var userId = CurrentUserId;
        var items = await _db.CartItems.Where(c => c.UserId == userId).ToListAsync();
        _db.CartItems.RemoveRange(items);
        await _db.SaveChangesAsync();
        return Ok(await BuildCart(userId));
    }

    private async Task<CartResponse> BuildCart(int userId)
    {
        var items = await _db.CartItems
            .AsNoTracking()
            .Where(c => c.UserId == userId)
            .OrderBy(c => c.CreatedAt)
            .Select(c => new CartItemResponse(
                c.Id,
                c.ProductId,
                c.Product!.Name,
                c.Product.Price,
                c.Quantity,
                Math.Round(c.Product.Price * c.Quantity, 2),
                c.Product.ImageUrl,
                c.Product.Stock))
            .ToListAsync();

        var subtotal = Math.Round(items.Sum(i => i.LineTotal), 2);
        var shipping = items.Count == 0 || subtotal >= FreeShippingThreshold ? 0m : FlatShipping;

        return new CartResponse(items, subtotal, shipping, Math.Round(subtotal + shipping, 2), items.Sum(i => i.Quantity));
    }
}
