namespace RemoteSim.Api.Data;

/// <summary>One streamed X-Plane cockpit, e.g. "Seat A" at https://SERVER-IP:8441.</summary>
public class Seat
{
    public int Id { get; set; }
    public string Name { get; set; } = "";

    /// <summary>Browser address of the seat. Changes when the cloud server gets a new IP.</summary>
    public string Url { get; set; } = "";

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public List<AppUser> Users { get; set; } = [];
}
