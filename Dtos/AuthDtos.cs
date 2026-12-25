using System.ComponentModel.DataAnnotations;

namespace EcommerceApi.Dtos;

public record RegisterRequest(
    [property: Required, MaxLength(120)] string FullName,
    [property: Required, EmailAddress, MaxLength(200)] string Email,
    [property: Required, MinLength(8), MaxLength(72)] string Password);

public record LoginRequest(
    [property: Required, EmailAddress] string Email,
    [property: Required] string Password);

public record UserResponse(int Id, string FullName, string Email, string Role);

public record AuthResponse(string Token, DateTime ExpiresAt, UserResponse User);
