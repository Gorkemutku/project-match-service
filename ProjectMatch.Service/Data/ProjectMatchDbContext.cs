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

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<ProjectPost>(entity =>
            {
                entity.Property(x => x.OwnerName).HasMaxLength(100).IsRequired();
                entity.Property(x => x.Status).HasConversion<string>().HasMaxLength(16);

                // Bir ilanın çok rolü olur; ilan silinince rolleri de silinir.
                entity.HasMany(x => x.Roles)
                    .WithOne()
                    .HasForeignKey(x => x.ProjectPostId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<ProjectRole>(entity =>
            {
                // Id'yi biz üretiyoruz; EF yeni rolü "zaten var" sanıp güncellemeye çalışmasın.
                entity.Property(x => x.Id).ValueGeneratedNever();
                entity.Property(x => x.Title).HasMaxLength(100).IsRequired();
            });
        }
    }
}
