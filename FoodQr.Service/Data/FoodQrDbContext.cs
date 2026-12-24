using FoodQr.Service.Models;
using Microsoft.EntityFrameworkCore;

namespace FoodQr.Service.Data;

public class FoodQrDbContext : DbContext
{
    public FoodQrDbContext(DbContextOptions<FoodQrDbContext> options) : base(options) { }

    public DbSet<MealQrOffer> MealQrOffers => Set<MealQrOffer>();
    public DbSet<MealQrRequest> MealQrRequests => Set<MealQrRequest>();
    public DbSet<MealQrComplaint> MealQrComplaints => Set<MealQrComplaint>();
    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<MealQrOffer>(entity =>
        {
            entity.HasKey(x => x.Id);

            entity.Property(x => x.SellerName).HasMaxLength(100).IsRequired();
            entity.Property(x => x.DiningHall).HasMaxLength(120).IsRequired();
            entity.Property(x => x.QrStorageKey).HasMaxLength(260).IsRequired();
            entity.Property(x => x.Status).HasConversion<string>().HasMaxLength(32);

            entity.Property(x => x.MealPeriod).HasConversion<string>().HasMaxLength(16);

            // PostgreSQL'in her satırda tuttuğu sürüm (xmin): biz okuduktan sonra satır değiştiyse kayıt reddedilir.
            entity.Property<uint>("Version").IsRowVersion();

            entity.HasIndex(x => new { x.MealDate, x.BuyerUserId })
                .IsUnique()
                .HasFilter("\"BuyerUserId\" IS NOT NULL AND \"Status\" IN ('Transferred', 'Completed')");

            entity.HasIndex(x => new { x.MealDate, x.SellerUserId })
                .IsUnique()
                .HasFilter("\"Status\" IN ('Available', 'Transferred', 'Completed')");

            // Bir kişi aynı gün yalnızca bir ilan açabilir; iptal edilen ilan sayılmaz.
            entity.HasIndex(x => new { x.OfferedOn, x.SellerUserId })
                .IsUnique()
                .HasFilter("\"Status\" <> 'Cancelled'");
        });

        modelBuilder.Entity<MealQrRequest>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Status).HasConversion<string>().HasMaxLength(32);

            entity.Property(x => x.RequesterName).HasMaxLength(100).IsRequired();
            entity.Property<uint>("Version").IsRowVersion();

            entity.HasOne(x => x.Offer)
                .WithMany(x => x.Requests)
                .HasForeignKey(x => x.OfferId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(x => new { x.OfferId, x.RequesterUserId }).IsUnique();
        });

        modelBuilder.Entity<MealQrComplaint>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Reason).HasConversion<string>().HasMaxLength(32);
            entity.Property(x => x.DismissedByName).HasMaxLength(100);

            entity.HasOne(x => x.Offer)
                .WithMany()
                .HasForeignKey(x => x.OfferId)
                .OnDelete(DeleteBehavior.Cascade);

            // Bir devir için yalnızca bir şikayet.
            entity.HasIndex(x => x.OfferId).IsUnique();
            // Satıcının şikayet sayısı her listelemede sorulduğu için.
            entity.HasIndex(x => x.SellerUserId);
        });

        modelBuilder.Entity<OutboxMessage>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Payload).IsRequired();

            // Yalnızca bekleyenleri içerir; tablo büyüse de sorgu hızlı kalır.
            entity.HasIndex(x => x.CreatedAt).HasFilter("\"SentAt\" IS NULL");
        });
    }
}