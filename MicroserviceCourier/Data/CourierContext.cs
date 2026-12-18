using Microsoft.EntityFrameworkCore;
using MicroserviceCourier.Models;

namespace MicroserviceCourier.Data;

public class CourierContext : DbContext
{
    public CourierContext(DbContextOptions<CourierContext> options) : base(options) { }

    public DbSet<Courier> Couriers => Set<Courier>();
    public DbSet<Delivery> Deliveries => Set<Delivery>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Courier>()
            .HasMany<Delivery>()
            .WithOne()
            .HasForeignKey(d => d.CourierId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
