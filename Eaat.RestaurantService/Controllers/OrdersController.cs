using Eaat.RestaurantService.Integration; 
using Eaat.RestaurantService.Persistence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Eaat.RestaurantService.Controllers;

[ApiController]
[Route("api/[controller]")]
public class OrdersController : ControllerBase
{
    private readonly RestaurantContext _context;
    private readonly OrderServiceClient _orderClient;

    public OrdersController(RestaurantContext context, OrderServiceClient orderClient)
    {
        _context = context;
        _orderClient = orderClient;
    }

    [HttpGet]
    public async Task<IActionResult> GetPending()
    {
        var orders = await _context.IncomingOrders
            .Where(o => o.Status == "Pending")
            .ToListAsync();

        return Ok(orders);
    }

    [HttpPost("{orderId}/accept")]
    public async Task<IActionResult> AcceptOrder(Guid orderId)
    {
        var order = await _context.IncomingOrders.FindAsync(orderId);

        if (order == null) return NotFound("Ordren findes ikke.");
        if (order.Status == "Accepted") return BadRequest("Ordren er allerede accepteret.");

        // 1. Opdater status lokalt
        order.Status = "Accepted";
        await _context.SaveChangesAsync();

        // 2. Fortæl OrderService via vores Polly-beskyttede klient
        try
        {
            await _orderClient.NotifyAcceptedAsync(orderId);
            return Ok($"Ordre {orderId} er nu accepteret!");
        }
        catch (Exception ex)
        {
            // Hvis Polly opgiver, ruller vi status tilbage (simpel kompensation)
            order.Status = "Pending";
            await _context.SaveChangesAsync();
            return StatusCode(500, $"Kunne ikke kontakte OrderService: {ex.Message}");
        }
    }
}