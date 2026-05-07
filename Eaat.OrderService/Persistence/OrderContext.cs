using Eaat.OrderService.Domain;
using Microsoft.EntityFrameworkCore;

namespace Eaat.OrderService.Persistence;

public class OrderContext : DbContext
{
    public OrderContext(DbContextOptions<OrderContext> options) : base(options) { }

    public DbSet<Order> Orders { get; set; }
    public DbSet<OutboxMessage> OutboxMessages { get; set; }
    public DbSet<Delivery> Deliveries { get; set; }
}