using Eaat.CourierService.Messaging;
using Eaat.CourierService.Persistence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Eaat.CourierService.Controllers;

[ApiController]
[Route("api/[controller]")]
public class DeliveriesController : ControllerBase
{
    private readonly CourierContext _context;
    private readonly ClaimRequester _claimRequester;

    public DeliveriesController(CourierContext context, ClaimRequester claimRequester)
    {
        _context = context;
        _claimRequester = claimRequester;
    }

    // 1. Se alle ledige leveringer (Dem som OfferConsumer har opsnappet)
    [HttpGet]
    public async Task<IActionResult> GetAvailable()
    {
        var deliveries = await _context.AvailableDeliveries
            .Where(d => d.Status == "Available")
            .ToListAsync();
        return Ok(deliveries);
    }

    // 2. Forsøg at vinde en opgave (Request/Reply mønsteret)
    [HttpPost("{id}/claim")]
    public async Task<IActionResult> Claim(Guid id, [FromQuery] Guid courierId)
    {
        var delivery = await _context.AvailableDeliveries.FindAsync(id);

        if (delivery == null)
            return NotFound("Leveringen findes ikke i kurerens system.");

        if (delivery.Status != "Available")
            return BadRequest("Du har allerede forsøgt at claime denne opgave.");

        // Nu bruger vi Request/Reply til at spørge OrderService: "Må jeg få den?"
        var result = await _claimRequester.ClaimAsync(id, courierId);

        if (result.Success)
        {
            delivery.Status = "Won";
            await _context.SaveChangesAsync();
            return Ok(new { Message = "Tillykke! Du vandt opgaven.", DeliveryId = id });
        }

        // Hvis en anden kurer var hurtigere
        delivery.Status = "Lost";
        await _context.SaveChangesAsync();
        return Conflict(new { Message = "Desværre, en anden kurer fik opgaven først.", DeliveryId = id });
    }
}
