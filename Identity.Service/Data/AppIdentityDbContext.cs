using Identity.Service.Models;
using Microsoft.EntityFrameworkCore;

namespace Identity.Service.Data;

public class AppIdentityDbContext(DbContextOptions<AppIdentityDbContext> options) : DbContext(options)
{
    public DbSet<AppUser> Users => Set<AppUser>();
    public DbSet<PendingRegistration> PendingRegistrations => Set<PendingRegistration>();
    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<AppUser>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Email).HasMaxLength(254).IsRequired();
            entity.Property(x => x.FullName).HasMaxLength(100).IsRequired();
            entity.Property(x => x.PasswordHash).IsRequired();

            // Aynı e-postayla iki hesap açılamaz.
            entity.HasIndex(x => x.Email).IsUnique();
        });

        modelBuilder.Entity<PendingRegistration>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Email).HasMaxLength(254).IsRequired();
            entity.Property(x => x.FullName).HasMaxLength(100).IsRequired();
            entity.Property(x => x.PasswordHash).IsRequired();
            entity.Property(x => x.CodeHash).IsRequired();

            // Unique değil: başkası bu adresle kayıt başlatmış olsa da asıl sahibi kayıt olabilmeli.
            entity.HasIndex(x => new { x.Email, x.CreatedAt });
        });

        modelBuilder.Entity<OutboxMessage>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Payload).IsRequired();
            entity.HasIndex(x => x.CreatedAt).HasFilter("\"SentAt\" IS NULL");
        });
    }
}
