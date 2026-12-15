using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace RemoteSim.Api.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : IdentityDbContext<AppUser>(options)
{
    public DbSet<Seat> Seats => Set<Seat>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<AppUser>(user =>
        {
            user.Property(u => u.FullName).HasMaxLength(200);
            user.HasOne(u => u.Seat)
                .WithMany(s => s.Users)
                .HasForeignKey(u => u.SeatId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        builder.Entity<Seat>(seat =>
        {
            seat.Property(s => s.Name).HasMaxLength(100);
            seat.Property(s => s.Url).HasMaxLength(500);
            seat.HasIndex(s => s.Name).IsUnique();
        });
    }
}
