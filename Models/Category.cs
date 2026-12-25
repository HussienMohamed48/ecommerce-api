using System.ComponentModel.DataAnnotations;

namespace EcommerceApi.Models;

/// <summary>A top-level catalogue group such as Audio or Home Office.</summary>
public class Category
{
    public int Id { get; set; }

    [MaxLength(80)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(80)]
    public string Slug { get; set; } = string.Empty;

    [MaxLength(300)]
    public string Description { get; set; } = string.Empty;

    public List<Product> Products { get; set; } = new();
}
