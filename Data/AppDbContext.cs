using KundliSoftware.Models;
using Microsoft.EntityFrameworkCore;

namespace KundliSoftware.Data;
public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<Product> Products => Set<Product>();
    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<Order>().HasIndex(x => x.PublicId).IsUnique();
        b.Entity<Order>().Property(x => x.PaymentStatus).HasConversion<string>();
        b.Entity<Order>().Property(x => x.DeliveryStatus).HasConversion<string>();
        b.Entity<Order>().Property(x => x.Amount).IsRequired();
        b.Entity<Product>().HasIndex(x => x.Name).IsUnique();
        b.Entity<Order>().HasOne(x => x.Product).WithMany(x => x.Orders).HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.Restrict);
    }
}