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

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<ProjectPost>(entity =>
            {
                entity.Property(x => x.OwnerName).HasMaxLength(100).IsRequired();
                entity.Property(x => x.Status).HasConversion<string>().HasMaxLength(16);
            });
        }
    }
}
