using Microsoft.EntityFrameworkCore;
using RemoteSim.Api.Data;

namespace RemoteSim.Api.Endpoints;

/// <summary>Admin-only management of the X-Plane seats users are sent to.</summary>
public static class AdminSeatEndpoints
{
    public static void MapAdminSeatEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/admin/seats")
            .WithTags("Admin: seats")
            .RequireAuthorization(Policies.Admin);

        group.MapGet("/", async (AppDbContext db) =>
            Results.Ok(await db.Seats
                .OrderBy(s => s.Name)
                .Select(s => new SeatDto(s.Id, s.Name, s.Url, s.Users.Count))
                .ToListAsync()));

        group.MapPost("/", async (SaveSeatRequest request, AppDbContext db) =>
        {
            var name = request.Name.Trim();
            if (await db.Seats.AnyAsync(s => s.Name == name))
                return DuplicateName();

            var seat = new Seat { Name = name, Url = request.Url.Trim() };
            db.Seats.Add(seat);
            await db.SaveChangesAsync();
            return Results.Created($"/api/admin/seats/{seat.Id}", new SeatDto(seat.Id, seat.Name, seat.Url, 0));
        });

        group.MapPut("/{id:int}", async (int id, SaveSeatRequest request, AppDbContext db) =>
        {
            var seat = await db.Seats.FindAsync(id);
            if (seat is null) return Results.NotFound();

            var name = request.Name.Trim();
            if (await db.Seats.AnyAsync(s => s.Name == name && s.Id != id))
                return DuplicateName();

            seat.Name = name;
            seat.Url = request.Url.Trim();
            await db.SaveChangesAsync();
            var userCount = await db.Users.CountAsync(u => u.SeatId == id);
            return Results.Ok(new SeatDto(seat.Id, seat.Name, seat.Url, userCount));
        });

        // Users on a deleted seat keep their account; their seat is cleared.
        group.MapDelete("/{id:int}", async (int id, AppDbContext db) =>
        {
            var seat = await db.Seats.FindAsync(id);
            if (seat is null) return Results.NotFound();

            db.Seats.Remove(seat);
            await db.SaveChangesAsync();
            return Results.NoContent();
        });
    }

    private static IResult DuplicateName() =>
        Results.ValidationProblem(new Dictionary<string, string[]>
        {
            ["name"] = ["A seat with this name already exists."],
        });
}
