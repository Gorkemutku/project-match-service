using Microsoft.EntityFrameworkCore;
using Sharing.Service.Models;

namespace Sharing.Service.Data;

public class SharingDbContext(DbContextOptions<SharingDbContext> options) : DbContext(options)
{
    public DbSet<Listing> Listings => Set<Listing>();
    public DbSet<ListingRequest> Requests => Set<ListingRequest>();
    public DbSet<ListingPhoto> Photos => Set<ListingPhoto>();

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

        modelBuilder.Entity<ListingRequest>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.Property(x => x.RequesterName).HasMaxLength(100).IsRequired();
            entity.Property(x => x.Message).HasMaxLength(1000).IsRequired();
            entity.Property(x => x.ContactEmail).HasMaxLength(254).IsRequired();
            entity.Property(x => x.Status).HasConversion<string>().HasMaxLength(16);

            // İlan silinince istekleri de silinir.
            entity.HasOne(x => x.Listing)
                .WithMany(x => x.Requests)
                .HasForeignKey(x => x.ListingId)
                .OnDelete(DeleteBehavior.Cascade);

            // Bir kişi aynı ilana bir istek gönderir.
            entity.HasIndex(x => new { x.ListingId, x.RequesterUserId }).IsUnique();

            // Bir ilanda en fazla bir kişi seçilir.
            entity.HasIndex(x => x.ListingId)
                .IsUnique()
                .HasFilter("\"Status\" = 'Accepted'")
                .HasDatabaseName("IX_Requests_OneAcceptedPerListing");

            entity.HasIndex(x => x.RequesterUserId); // İsteklerim
        });

        modelBuilder.Entity<ListingPhoto>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.Property(x => x.ContentType).HasMaxLength(32).IsRequired();

            // İlan başına bir fotoğraf (ListingId unique olur); ilan silinince fotoğrafı da silinir.
            entity.HasOne<Listing>()
                .WithOne()
                .HasForeignKey<ListingPhoto>(x => x.ListingId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
