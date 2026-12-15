using Microsoft.AspNetCore.Identity;

namespace RemoteSim.Api.Data;

/// <summary>A person who can sign in: an admin, or a pilot who is sent to an X-Plane seat.</summary>
public class AppUser : IdentityUser
{
    public string FullName { get; set; } = "";

    /// <summary>Inactive users cannot sign in.</summary>
    public bool IsActive { get; set; } = true;

    /// <summary>The X-Plane seat this user is sent to after signing in.</summary>
    public int? SeatId { get; set; }
    public Seat? Seat { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
