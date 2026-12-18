using System.ComponentModel.DataAnnotations;

namespace WebApplication1.DTOs;

/// <summary>Guest registration details.</summary>
public sealed record RegisterRequest
{
    [Required, MaxLength(100)]
    public required string Name { get; init; }

    [Required, EmailAddress, MaxLength(256)]
    public required string Email { get; init; }

    [Phone, MaxLength(32)]
    public string? PhoneNumber { get; init; }

    [Required, MinLength(12), MaxLength(128)]
    public required string Password { get; init; }
}

/// <summary>Credentials used to sign in.</summary>
public sealed record LoginRequest
{
    [Required, EmailAddress, MaxLength(256)]
    public required string Email { get; init; }

    [Required, MaxLength(128)]
    public required string Password { get; init; }
}

/// <summary>Profile fields that the signed-in user can change.</summary>
public sealed record UpdateProfileRequest
{
    [Required, MaxLength(100)]
    public required string Name { get; init; }

    [Required, EmailAddress, MaxLength(256)]
    public required string Email { get; init; }

    [Phone, MaxLength(32)]
    public string? PhoneNumber { get; init; }
}

/// <summary>Current and replacement password for a signed-in user.</summary>
public sealed record ChangePasswordRequest
{
    [Required, MaxLength(128)]
    public required string CurrentPassword { get; init; }

    [Required, MinLength(12), MaxLength(128)]
    public required string NewPassword { get; init; }
}

/// <summary>Public account information for the current user or an administrator.</summary>
public sealed record UserResponse(
    int Id,
    string Email,
    string Name,
    string? PhoneNumber,
    int? GuestId,
    IReadOnlyList<string> Roles);

/// <summary>Anti-forgery request token required for state-changing API calls.</summary>
public sealed record CsrfTokenResponse(string RequestToken);

/// <summary>Role to assign to an account.</summary>
public sealed record AssignRoleRequest
{
    [Required, RegularExpression("^(Guest|Admin)$")]
    public required string Role { get; init; }
}

/// <summary>Account summary returned by the user administration API.</summary>
public sealed record AdminUserResponse(
    int Id,
    string Email,
    string? PhoneNumber,
    int? GuestId,
    IReadOnlyList<string> Roles,
    bool IsLockedOut);
