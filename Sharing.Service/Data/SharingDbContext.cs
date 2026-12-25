using Microsoft.EntityFrameworkCore;
using Sharing.Service.Models;

namespace Sharing.Service.Data;

public class SharingDbContext(DbContextOptions<SharingDbContext> options) : DbContext(options)
{
    public DbSet<Listing> Listings => Set<Listing>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Listing>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.Property(x => x.OwnerName).HasMaxLength(100).IsRequired();
            entity.Property(x => x.Title).HasMaxLength(150).IsRequired();
            entity.Property(x => x.Description).HasMaxLength(2000).IsRequired();
            entity.Property(x => x.ContactEmail).HasMaxLength(254).IsRequired();

            // Tabloda 0/1 yerine "Offer", "Book" gibi okunur yazılır.
            entity.Property(x => x.Type).HasConversion<string>().HasMaxLength(16);
            entity.Property(x => x.Category).HasConversion<string>().HasMaxLength(16);
            entity.Property(x => x.Status).HasConversion<string>().HasMaxLength(16);

            entity.HasIndex(x => new { x.Status, x.CreatedAt }); // Açık ilanlar listesi
            entity.HasIndex(x => x.OwnerUserId);                 // İlanlarım
        });
    }
}
