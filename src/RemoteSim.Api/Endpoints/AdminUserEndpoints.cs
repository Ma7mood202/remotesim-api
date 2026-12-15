using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using RemoteSim.Api.Data;

namespace RemoteSim.Api.Endpoints;

/// <summary>Admin-only user management. There is no self sign-up: admins add every user.</summary>
public static class AdminUserEndpoints
{
    public static void MapAdminUserEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/admin/users")
            .WithTags("Admin: users")
            .RequireAuthorization(Policies.Admin);

        group.MapGet("/", async (AppDbContext db) => Results.Ok(await ListAsync(db)));

        group.MapPost("/", async (CreateUserRequest request, UserManager<AppUser> users, AppDbContext db) =>
        {
            var invalid = await ValidateRoleAndSeatAsync(request.Role, request.SeatId, db);
            if (invalid is not null) return invalid;

            var user = new AppUser
            {
                UserName = request.Email.Trim(),
                Email = request.Email.Trim(),
                EmailConfirmed = true,
                FullName = request.FullName.Trim(),
                SeatId = request.SeatId,
            };
            var created = await users.CreateAsync(user, request.Password);
            if (!created.Succeeded) return IdentityProblem(created);

            await users.AddToRoleAsync(user, request.Role);
            return Results.Created($"/api/admin/users/{user.Id}", await GetAsync(db, user.Id));
        });

        group.MapPut("/{id}", async (string id, UpdateUserRequest request, ClaimsPrincipal me,
            UserManager<AppUser> users, AppDbContext db) =>
        {
            var user = await users.FindByIdAsync(id);
            if (user is null) return Results.NotFound();

            var invalid = await ValidateRoleAndSeatAsync(request.Role, request.SeatId, db);
            if (invalid is not null) return invalid;

            var isSelf = users.GetUserId(me) == id;
            if (isSelf && (!request.IsActive || request.Role != Roles.Admin))
                return Results.Problem("You cannot deactivate yourself or remove your own admin role.", statusCode: 400);

            var wasActive = user.IsActive;
            user.FullName = request.FullName.Trim();
            user.IsActive = request.IsActive;
            user.SeatId = request.SeatId;
            var updated = await users.UpdateAsync(user);
            if (!updated.Succeeded) return IdentityProblem(updated);

            var currentRoles = await users.GetRolesAsync(user);
            if (!currentRoles.SequenceEqual([request.Role]))
            {
                await users.RemoveFromRolesAsync(user, currentRoles);
                await users.AddToRoleAsync(user, request.Role);
            }

            // Signs the user out of existing sessions when they are deactivated or their role changes.
            if ((wasActive && !user.IsActive) || !currentRoles.SequenceEqual([request.Role]))
                await users.UpdateSecurityStampAsync(user);

            return Results.Ok(await GetAsync(db, user.Id));
        });

        group.MapPost("/{id}/password", async (string id, ResetPasswordRequest request, UserManager<AppUser> users) =>
        {
            var user = await users.FindByIdAsync(id);
            if (user is null) return Results.NotFound();

            var token = await users.GeneratePasswordResetTokenAsync(user);
            var reset = await users.ResetPasswordAsync(user, token, request.NewPassword);
            if (!reset.Succeeded) return IdentityProblem(reset);

            await users.SetLockoutEndDateAsync(user, null);
            await users.ResetAccessFailedCountAsync(user);
            return Results.NoContent();
        });

        group.MapDelete("/{id}", async (string id, ClaimsPrincipal me, UserManager<AppUser> users) =>
        {
            if (users.GetUserId(me) == id)
                return Results.Problem("You cannot delete your own account.", statusCode: 400);

            var user = await users.FindByIdAsync(id);
            if (user is null) return Results.NotFound();

            var deleted = await users.DeleteAsync(user);
            return deleted.Succeeded ? Results.NoContent() : IdentityProblem(deleted);
        });
    }

    private static async Task<IResult?> ValidateRoleAndSeatAsync(string role, int? seatId, AppDbContext db)
    {
        if (!Roles.All.Contains(role))
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["role"] = [$"Role must be one of: {string.Join(", ", Roles.All)}."],
            });

        if (seatId is not null && !await db.Seats.AnyAsync(s => s.Id == seatId))
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["seatId"] = ["That seat does not exist."],
            });

        return null;
    }

    private static IResult IdentityProblem(IdentityResult result) =>
        Results.ValidationProblem(result.Errors
            .GroupBy(e => e.Code)
            .ToDictionary(g => g.Key, g => g.Select(e => e.Description).ToArray()));

    private static async Task<List<UserDto>> ListAsync(AppDbContext db, string? onlyId = null)
    {
        var roleRows = await (
            from ur in db.UserRoles
            join r in db.Roles on ur.RoleId equals r.Id
            where onlyId == null || ur.UserId == onlyId
            select new { ur.UserId, r.Name }).ToListAsync();
        var roleByUser = roleRows.GroupBy(x => x.UserId).ToDictionary(g => g.Key, g => g.First().Name);

        var users = await db.Users
            .Where(u => onlyId == null || u.Id == onlyId)
            .OrderBy(u => u.FullName)
            .Select(u => new { u.Id, u.Email, u.FullName, u.IsActive, u.SeatId, SeatName = u.Seat != null ? u.Seat.Name : null, u.CreatedAt })
            .ToListAsync();

        return users.Select(u => new UserDto(
            u.Id, u.Email ?? "", u.FullName, roleByUser.GetValueOrDefault(u.Id), u.IsActive,
            u.SeatId, u.SeatName, u.CreatedAt)).ToList();
    }

    private static async Task<UserDto?> GetAsync(AppDbContext db, string id) =>
        (await ListAsync(db, id)).FirstOrDefault();
}
