using System.ComponentModel.DataAnnotations;

namespace EcommerceApi.Dtos;

public record CategoryResponse(int Id, string Name, string Slug, string Description, int ProductCount);

public record CategoryRequest(
    [Required, MaxLength(80)] string Name,
    [Required, MaxLength(80)] string Slug,
    [MaxLength(300)] string Description = "");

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
    [Required, MaxLength(160)] string Name,
    [Required, MaxLength(160)] string Slug,
    [MaxLength(1000)] string Description,
    [Range(1, 1_000_000)] decimal Price,
    [Range(0, 1_000_000)] int Stock,
    [MaxLength(400)] string ImageUrl,
    [Range(1, int.MaxValue)] int CategoryId);

public record PagedResponse<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalItems, int TotalPages);
