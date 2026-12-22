using Microsoft.EntityFrameworkCore;
using ProjectMatch.Service.Models;
namespace ProjectMatch.Service.Data
{
    public class ProjectMatchDbContext : DbContext
    {
        public ProjectMatchDbContext(DbContextOptions<ProjectMatchDbContext> options) : base(options)
        {
        }
        public DbSet<ProjectPost> ProjectPosts => Set<ProjectPost>();
        public DbSet<ProjectRole> ProjectRoles => Set<ProjectRole>();
        public DbSet<ProjectApplication> ProjectApplications => Set<ProjectApplication>();
        public DbSet<StudentProfile> StudentProfiles => Set<StudentProfile>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<ProjectPost>(entity =>
            {
                entity.Property(x => x.OwnerName).HasMaxLength(100).IsRequired();
                entity.Property(x => x.ContactEmail).HasMaxLength(254);
                entity.Property(x => x.Status).HasConversion<string>().HasMaxLength(16);

                // Bir ilanın çok rolü olur; ilan silinince rolleri de silinir.
                entity.HasMany(x => x.Roles)
                    .WithOne(x => x.ProjectPost)
                    .HasForeignKey(x => x.ProjectPostId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<ProjectRole>(entity =>
            {
                // Id'yi biz üretiyoruz; EF yeni rolü "zaten var" sanıp güncellemeye çalışmasın.
                entity.Property(x => x.Id).ValueGeneratedNever();
                entity.Property(x => x.Title).HasMaxLength(100).IsRequired();
            });

            modelBuilder.Entity<StudentProfile>(entity =>
            {
                entity.HasKey(x => x.UserId);
                entity.Property(x => x.UserId).ValueGeneratedNever(); // Kimliği Identity.Service verir.
                entity.Property(x => x.FullName).HasMaxLength(100).IsRequired();
                entity.Property(x => x.Department).HasMaxLength(100).IsRequired();
                entity.Property(x => x.About).HasMaxLength(1000).IsRequired();
            });

            modelBuilder.Entity<ProjectApplication>(entity =>
            {
                entity.Property(x => x.ApplicantName).HasMaxLength(100).IsRequired();
                entity.Property(x => x.Message).HasMaxLength(1000).IsRequired();
                entity.Property(x => x.ContactEmail).HasMaxLength(254).IsRequired();
                entity.Property(x => x.Status).HasConversion<string>().HasMaxLength(16);

                // Satır sürümü (xmin): aynı anda kabul ve geri çekme gelirse biri reddedilir.
                entity.Property<uint>("Version").IsRowVersion();

                entity.HasOne(x => x.Role)
                    .WithMany()
                    .HasForeignKey(x => x.ProjectRoleId)
                    .OnDelete(DeleteBehavior.Cascade);

                // Aynı role iki kez başvurulamaz; farklı rollere başvurulabilir.
                entity.HasIndex(x => new { x.ProjectRoleId, x.ApplicantUserId }).IsUnique();
                entity.HasIndex(x => x.ApplicantUserId);
            });
        }
    }
}
