using Eaat.CourierService.Domain;
using Microsoft.EntityFrameworkCore;

namespace Eaat.CourierService.Persistence;

public class CourierContext : DbContext
{
    public CourierContext(DbContextOptions<CourierContext> options) : base(options) { }

    public DbSet<AvailableDelivery> AvailableDeliveries { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<AvailableDelivery>().HasKey(x => x.DeliveryId);
    }
}