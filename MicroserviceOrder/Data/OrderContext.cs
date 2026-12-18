using Microsoft.EntityFrameworkCore;
using MicroserviceOrder.Models;

namespace MicroserviceOrder.Data;

public class OrderContext : DbContext
{
    public OrderContext(DbContextOptions<OrderContext> options) : base(options) { }

    public DbSet<FoodOrder> Orders => Set<FoodOrder>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<FoodOrder>()
            .HasMany(o => o.Items)
            .WithOne()
            .HasForeignKey(i => i.FoodOrderId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<OrderItem>().Property(i => i.UnitPrice).HasPrecision(10, 2);
    }
}
