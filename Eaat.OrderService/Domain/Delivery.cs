namespace Eaat.OrderService.Domain;

public class Delivery
{
    public Guid Id { get; set; }
    public Guid OrderId { get; set; }
    public string Status { get; set; } = string.Empty;
    public Guid? ClaimedByCourierId { get; set; }
    public DateTime? ClaimedAtUtc { get; set; }
}