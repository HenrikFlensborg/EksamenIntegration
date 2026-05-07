using Eaat.RestaurantService.Domain;
using Microsoft.EntityFrameworkCore;

namespace Eaat.RestaurantService.Persistence;

public class RestaurantContext : DbContext
{
    public RestaurantContext(DbContextOptions<RestaurantContext> options) : base(options) { }
    public DbSet<IncomingOrder> IncomingOrders { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Fortæller EF Core at OrderId er nøglen
        modelBuilder.Entity<IncomingOrder>().HasKey(x => x.OrderId);
    }
}
