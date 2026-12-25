using System.ComponentModel.DataAnnotations;

namespace EcommerceApi.Dtos;

public record CategoryResponse(int Id, string Name, string Slug, string Description, int ProductCount);

public record CategoryRequest(
    [property: Required, MaxLength(80)] string Name,
    [property: Required, MaxLength(80)] string Slug,
    [property: MaxLength(300)] string Description = "");

public record ProductResponse(
    int Id,
    string Name,
    string Slug,
    string Description,
    decimal Price,
    int Stock,
    string ImageUrl,
    int CategoryId,
    string CategoryName,
    bool InStock);

public record ProductRequest(
    [property: Required, MaxLength(160)] string Name,
    [property: Required, MaxLength(160)] string Slug,
    [property: MaxLength(1000)] string Description,
    [property: Range(1, 1_000_000)] decimal Price,
    [property: Range(0, 1_000_000)] int Stock,
    [property: MaxLength(400)] string ImageUrl,
    [property: Range(1, int.MaxValue)] int CategoryId);

public record PagedResponse<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalItems, int TotalPages);
