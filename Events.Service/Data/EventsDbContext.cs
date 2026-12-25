using Events.Service.Models;
using Microsoft.EntityFrameworkCore;

namespace Events.Service.Data;

public class EventsDbContext(DbContextOptions<EventsDbContext> options) : DbContext(options)
{
    public DbSet<Club> Clubs => Set<Club>();
    public DbSet<ClubManager> ClubManagers => Set<ClubManager>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Club>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Name).HasMaxLength(100).IsRequired();
            entity.Property(x => x.NameKey).HasMaxLength(100).IsRequired();
            entity.HasIndex(x => x.NameKey).IsUnique(); // Aynı kulüp iki kez eklenemez.
        });

        modelBuilder.Entity<ClubManager>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.Property(x => x.UserName).HasMaxLength(100).IsRequired();
            entity.Property(x => x.UserEmail).HasMaxLength(254).IsRequired();
            entity.Property(x => x.Status).HasConversion<string>().HasMaxLength(16);

            entity.HasOne(x => x.Club)
                .WithMany(x => x.Managers)
                .HasForeignKey(x => x.ClubId)
                .OnDelete(DeleteBehavior.Cascade);

            // Bir kişinin bir kulüpte tek kaydı olur; yetki sorgusu da bu index'i kullanır.
            entity.HasIndex(x => new { x.ClubId, x.UserId }).IsUnique();
        });
    }
}
