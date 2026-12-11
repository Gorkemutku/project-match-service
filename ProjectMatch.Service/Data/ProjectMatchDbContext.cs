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
    }
}
