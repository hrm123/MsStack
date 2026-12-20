using Microsoft.EntityFrameworkCore;

namespace demoapis.repositories;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<User>()
            .HasIndex(u => u.UserName)
            .IsUnique();

        modelBuilder.Entity<OrderProduct>().HasOne(op => op.Product);
        modelBuilder.Entity<Order>().HasMany(o => o.OrderProducts);

    }

    // Example DbSet
    public DbSet<User> Users{get; set;}
    public DbSet<Product> Products{get; set;}
    public DbSet<Order> Orders{get; set;}
    public DbSet<OrderProduct> OrderProducts{get; set;}
}
