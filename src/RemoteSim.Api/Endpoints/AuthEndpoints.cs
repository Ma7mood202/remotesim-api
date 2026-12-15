using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using RemoteSim.Api.Data;

namespace RemoteSim.Api.Endpoints;

public static class AuthEndpoints
{
    public static void MapAuthEndpoints(this IEndpointRouteBuilder app)
    {
        var auth = app.MapGroup("/api/auth").WithTags("Auth");

        auth.MapPost("/login", async (
            LoginRequest request,
            UserManager<AppUser> users,
            SignInManager<AppUser> signIn,
            AppDbContext db) =>
        {
            var user = await users.FindByEmailAsync(request.Email);
            if (user is null || !user.IsActive)
                return InvalidLogin();

            var result = await signIn.PasswordSignInAsync(user, request.Password, isPersistent: false, lockoutOnFailure: true);
            if (result.IsLockedOut)
                return Results.Problem("Too many failed attempts. Try again in a few minutes.", statusCode: StatusCodes.Status423Locked);
            if (!result.Succeeded)
                return InvalidLogin();

            return Results.Ok(await BuildMeAsync(user.Id, users, db));
        }).AllowAnonymous();

        auth.MapPost("/logout", async (SignInManager<AppUser> signIn) =>
        {
            await signIn.SignOutAsync();
            return Results.NoContent();
        }).RequireAuthorization();

        auth.MapGet("/me", async (ClaimsPrincipal principal, UserManager<AppUser> users, AppDbContext db) =>
        {
            var userId = users.GetUserId(principal);
            var me = userId is null ? null : await BuildMeAsync(userId, users, db);
            return me is null ? Results.Unauthorized() : Results.Ok(me);
        }).RequireAuthorization();
    }

    private static IResult InvalidLogin() =>
        Results.Problem("Invalid email or password.", statusCode: StatusCodes.Status401Unauthorized);

    private static async Task<MeResponse?> BuildMeAsync(string userId, UserManager<AppUser> users, AppDbContext db)
    {
        var user = await db.Users.Include(u => u.Seat).FirstOrDefaultAsync(u => u.Id == userId);
        if (user is null || !user.IsActive)
            return null;

        var role = (await users.GetRolesAsync(user)).FirstOrDefault();
        var seat = user.Seat is null ? null : new SeatSummary(user.Seat.Id, user.Seat.Name, user.Seat.Url);
        return new MeResponse(user.Id, user.Email ?? "", user.FullName, role, seat);
    }
}
