using Eaat.Contracts;
using Eaat.OrderService.Domain;
using Eaat.OrderService.Persistence;
using Microsoft.AspNetCore.Mvc;
using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using System.ComponentModel;

namespace Eaat.OrderService.Controllers;

[ApiController]
[Route("api/[controller]")]
public class OrdersController : ControllerBase
{
    private readonly OrderContext _context;

    public OrdersController(OrderContext context)
    {
        _context = context;
    }

    [HttpPost]
    public async Task<IActionResult> Post([FromBody] OrderRequest request)
    {
        var orderId = Guid.NewGuid();
        var now = DateTime.UtcNow;

        // 1. Opret Ordren
        var order = new Order
        {
            Id = orderId,
            RestaurantId = request.RestaurantId,
            CustomerId = request.CustomerId ?? Guid.NewGuid(),
            Address = request.Address,
            State = OrderState.Placed,
            CreatedAt = now
        };

        // 2. Opret Outbox-beskeden (Eventet)
        var orderEvent = new OrderPlacedEvent
        {
            OrderId = orderId,
            RestaurantId = request.RestaurantId,
            Address = request.Address,
            OccurredAtUtc = now
        };

        var outboxMessage = new OutboxMessage
        {
            Id = Guid.NewGuid(),
            Type = nameof(OrderPlacedEvent),
            RoutingKey = $"order.placed.{request.RestaurantId}",
            Payload = JsonSerializer.Serialize(orderEvent),
            OccurredAtUtc = now
        };

        // 3. Gem BEGGE dele i én transaktion
        _context.Orders.Add(order);
        _context.OutboxMessages.Add(outboxMessage);

        await _context.SaveChangesAsync();

        return CreatedAtAction(nameof(Post), new { id = order.Id }, order);
    }

    [HttpPost("{id}/restaurant-accept")]
    public async Task<IActionResult> RestaurantAccept(Guid id)
    {
        var order = await _context.Orders.FindAsync(id);
        if (order == null) return NotFound();

        // 1. Opdater ordrestatus
        order.State = OrderState.AcceptedByRestaurant;

        // 2. Opret en ny levering
        var delivery = new Delivery
        {
            Id = Guid.NewGuid(),
            OrderId = order.Id,
            Status = "Offered"
        };
        _context.Deliveries.Add(delivery);

        // 3. Opret outbox besked til kurererne
        var offerEvent = new DeliveryOfferedEvent
        {
            DeliveryId = delivery.Id,
            OrderId = order.Id
        };

        var outboxMessage = new OutboxMessage
        {
            Id = Guid.NewGuid(),
            Type = nameof(DeliveryOfferedEvent),
            RoutingKey = "delivery.offered", // Sender til alle kurerer (fanout)
            Payload = JsonSerializer.Serialize(offerEvent),
            OccurredAtUtc = DateTime.UtcNow
        };
        _context.OutboxMessages.Add(outboxMessage);

        await _context.SaveChangesAsync();

        return Ok();
    }
}

public class OrderRequest
{
    [Required]
    [DefaultValue(typeof(Guid), "3fa85f64-5717-4562-b3fc-2c963f66afa6")]
    public Guid RestaurantId { get; set; }

    [DefaultValue(typeof(Guid), "123e4567-e89b-12d3-a456-426614174000")]
    public Guid? CustomerId { get; set; }

    [Required]
    [DefaultValue("Den Gamle Traver 42")]
    public string Address { get; set; }
}