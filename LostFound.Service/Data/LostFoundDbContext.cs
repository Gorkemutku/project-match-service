using LostFound.Service.Models;
using Microsoft.EntityFrameworkCore;

namespace LostFound.Service.Data;

public class LostFoundDbContext(DbContextOptions<LostFoundDbContext> options) : DbContext(options)
{
    public DbSet<LostFoundItem> Items => Set<LostFoundItem>();
    public DbSet<Claim> Claims => Set<Claim>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<LostFoundItem>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.Property(x => x.OwnerName).HasMaxLength(100).IsRequired();
            entity.Property(x => x.Title).HasMaxLength(150).IsRequired();
            entity.Property(x => x.Description).HasMaxLength(2000).IsRequired();
            entity.Property(x => x.Location).HasMaxLength(150).IsRequired();
            entity.Property(x => x.Question).HasMaxLength(300);
            entity.Property(x => x.ContactEmail).HasMaxLength(254).IsRequired();

            // Tabloda 0/1 yerine "Lost", "Open" gibi okunur yazılır.
            entity.Property(x => x.Type).HasConversion<string>().HasMaxLength(16);
            entity.Property(x => x.Status).HasConversion<string>().HasMaxLength(16);

            entity.HasIndex(x => new { x.Status, x.CreatedAt }); // Açık ilanlar listesi
            entity.HasIndex(x => x.OwnerUserId);                 // İlanlarım
        });

        modelBuilder.Entity<Claim>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.Property(x => x.ClaimantName).HasMaxLength(100).IsRequired();
            entity.Property(x => x.Message).HasMaxLength(1000).IsRequired();
            entity.Property(x => x.ContactEmail).HasMaxLength(254).IsRequired();
            entity.Property(x => x.Status).HasConversion<string>().HasMaxLength(16);

            // Bir ilana çok başvuru gelir; ilan silinince başvuruları da silinir.
            entity.HasOne(x => x.Item)
                .WithMany(x => x.Claims)
                .HasForeignKey(x => x.ItemId)
                .OnDelete(DeleteBehavior.Cascade);

            // Bir kişi aynı ilana bir kez başvurur.
            entity.HasIndex(x => new { x.ItemId, x.ClaimantUserId }).IsUnique();

            // Bir ilanda en fazla bir onaylı başvuru olur.
            entity.HasIndex(x => x.ItemId)
                .IsUnique()
                .HasFilter("\"Status\" = 'Accepted'")
                .HasDatabaseName("IX_Claims_OneAcceptedPerItem");

            entity.HasIndex(x => x.ClaimantUserId); // Başvurularım
        });
    }
}
