using Microsoft.EntityFrameworkCore;

namespace demoapis.repositories;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    // Example DbSet
    public DbSet<User> Users{get; set;}
}
