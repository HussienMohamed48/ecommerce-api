using EcommerceApi.Data;
using EcommerceApi.Dtos;
using EcommerceApi.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EcommerceApi.Controllers;

/// <summary>The product catalogue: public browsing, administrator writes.</summary>
[ApiController]
[Route("api/products")]
[Produces("application/json")]
public class ProductsController : ControllerBase
{
    private readonly AppDbContext _db;

    public ProductsController(AppDbContext db)
    {
        _db = db;
    }

    /// <summary>Lists live products with search, category filter, price range, sorting and paging.</summary>
    /// <param name="search">Matches the product name or description.</param>
    /// <param name="categoryId">Only products in this category.</param>
    /// <param name="minPrice">Lowest price to include.</param>
    /// <param name="maxPrice">Highest price to include.</param>
    /// <param name="inStock">When true, only products with stock left.</param>
    /// <param name="sort">price_asc, price_desc, name or newest. Defaults to newest.</param>
    /// <param name="page">1-based page number.</param>
    /// <param name="pageSize">Items per page, 1 to 50.</param>
    [HttpGet]
    [ProducesResponseType(typeof(PagedResponse<ProductResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResponse<ProductResponse>>> GetAll(
        [FromQuery] string? search,
        [FromQuery] int? categoryId,
        [FromQuery] decimal? minPrice,
        [FromQuery] decimal? maxPrice,
        [FromQuery] bool? inStock,
        [FromQuery] string? sort,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 12)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 50);

        var query = _db.Products.AsNoTracking().Where(p => !p.IsDeleted);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLowerInvariant();
            query = query.Where(p => p.Name.ToLower().Contains(term) || p.Description.ToLower().Contains(term));
        }

        if (categoryId is not null)
        {
            query = query.Where(p => p.CategoryId == categoryId);
        }

        if (minPrice is not null)
        {
            query = query.Where(p => p.Price >= minPrice);
        }

        if (maxPrice is not null)
        {
            query = query.Where(p => p.Price <= maxPrice);
        }

        if (inStock == true)
        {
            query = query.Where(p => p.Stock > 0);
        }

        query = sort switch
        {
            "price_asc" => query.OrderBy(p => p.Price),
            "price_desc" => query.OrderByDescending(p => p.Price),
            "name" => query.OrderBy(p => p.Name),
            _ => query.OrderByDescending(p => p.CreatedAt).ThenByDescending(p => p.Id)
        };

        var total = await query.CountAsync();
        var items = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(p => new ProductResponse(
                p.Id, p.Name, p.Slug, p.Description, p.Price, p.Stock, p.ImageUrl,
                p.CategoryId, p.Category!.Name, p.Stock > 0))
            .ToListAsync();

        return Ok(new PagedResponse<ProductResponse>(items, page, pageSize, total, (int)Math.Ceiling(total / (double)pageSize)));
    }

    /// <summary>Gets one live product by id.</summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(ProductResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ProductResponse>> GetById(int id)
    {
        var product = await _db.Products
            .AsNoTracking()
            .Where(p => p.Id == id && !p.IsDeleted)
            .Select(p => new ProductResponse(
                p.Id, p.Name, p.Slug, p.Description, p.Price, p.Stock, p.ImageUrl,
                p.CategoryId, p.Category!.Name, p.Stock > 0))
            .SingleOrDefaultAsync();

        return product is null ? NotFound() : Ok(product);
    }

    /// <summary>Adds a product. Administrator only.</summary>
    [HttpPost]
    [Authorize(Roles = Roles.Admin)]
    [ProducesResponseType(typeof(ProductResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ProductResponse>> Create(ProductRequest request)
    {
        var slug = request.Slug.Trim().ToLowerInvariant();
        if (await _db.Products.AnyAsync(p => p.Slug == slug))
        {
            return Problem(statusCode: StatusCodes.Status409Conflict, title: "Slug already used", detail: $"A product with the slug '{slug}' already exists.");
        }

        if (!await _db.Categories.AnyAsync(c => c.Id == request.CategoryId))
        {
            return Problem(statusCode: StatusCodes.Status409Conflict, title: "Unknown category", detail: $"No category with id {request.CategoryId}.");
        }

        var product = new Product
        {
            Name = request.Name.Trim(),
            Slug = slug,
            Description = request.Description.Trim(),
            Price = request.Price,
            Stock = request.Stock,
            ImageUrl = request.ImageUrl.Trim(),
            CategoryId = request.CategoryId
        };

        _db.Products.Add(product);
        await _db.SaveChangesAsync();

        var created = await GetById(product.Id);
        return CreatedAtAction(nameof(GetById), new { id = product.Id }, (created.Result as OkObjectResult)?.Value);
    }

    /// <summary>Updates a product. Administrator only.</summary>
    [HttpPut("{id:int}")]
    [Authorize(Roles = Roles.Admin)]
    [ProducesResponseType(typeof(ProductResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ProductResponse>> Update(int id, ProductRequest request)
    {
        var product = await _db.Products.SingleOrDefaultAsync(p => p.Id == id && !p.IsDeleted);
        if (product is null)
        {
            return NotFound();
        }

        product.Name = request.Name.Trim();
        product.Slug = request.Slug.Trim().ToLowerInvariant();
        product.Description = request.Description.Trim();
        product.Price = request.Price;
        product.Stock = request.Stock;
        product.ImageUrl = request.ImageUrl.Trim();
        product.CategoryId = request.CategoryId;
        product.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        return await GetById(id);
    }

    /// <summary>Removes a product from the catalogue. Administrator only.</summary>
    /// <remarks>The row is kept, flagged as deleted, so past orders still make sense.</remarks>
    [HttpDelete("{id:int}")]
    [Authorize(Roles = Roles.Admin)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(int id)
    {
        var product = await _db.Products.SingleOrDefaultAsync(p => p.Id == id && !p.IsDeleted);
        if (product is null)
        {
            return NotFound();
        }

        product.IsDeleted = true;
        product.UpdatedAt = DateTime.UtcNow;

        var cartItems = await _db.CartItems.Where(c => c.ProductId == id).ToListAsync();
        _db.CartItems.RemoveRange(cartItems);

        await _db.SaveChangesAsync();
        return NoContent();
    }
}
