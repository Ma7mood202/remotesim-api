using System.ComponentModel.DataAnnotations;

namespace RemoteSim.Api.Endpoints;

// ---- Auth
public record LoginRequest([Required, EmailAddress] string Email, [Required] string Password);

public record SeatSummary(int Id, string Name, string Url);

public record MeResponse(string Id, string Email, string FullName, string? Role, SeatSummary? Seat);

// ---- Admin: users
public record UserDto(
    string Id, string Email, string FullName, string? Role, bool IsActive,
    int? SeatId, string? SeatName, DateTime CreatedAt);

public record CreateUserRequest(
    [Required, EmailAddress, MaxLength(256)] string Email,
    [Required, MaxLength(200)] string FullName,
    [Required] string Password,
    [Required] string Role,
    int? SeatId);

public record UpdateUserRequest(
    [Required, MaxLength(200)] string FullName,
    [Required] string Role,
    bool IsActive,
    int? SeatId);

public record ResetPasswordRequest([Required] string NewPassword);

// ---- Admin: seats
public record SeatDto(int Id, string Name, string Url, int UserCount);

public record SaveSeatRequest(
    [Required, MaxLength(100)] string Name,
    [Required, Url, MaxLength(500)] string Url);
