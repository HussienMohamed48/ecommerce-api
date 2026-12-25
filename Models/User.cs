using System.ComponentModel.DataAnnotations;

namespace EcommerceApi.Models;

/// <summary>A customer or administrator account.</summary>
public class User
{
    public int Id { get; set; }

    [MaxLength(120)]
    public string FullName { get; set; } = string.Empty;

    [MaxLength(200)]
    public string Email { get; set; } = string.Empty;

    public string PasswordHash { get; set; } = string.Empty;

    [MaxLength(20)]
    public string Role { get; set; } = Roles.Customer;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public List<CartItem> CartItems { get; set; } = new();
    public List<Order> Orders { get; set; } = new();
}

public static class Roles
{
    public const string Customer = "Customer";
    public const string Admin = "Admin";
}
