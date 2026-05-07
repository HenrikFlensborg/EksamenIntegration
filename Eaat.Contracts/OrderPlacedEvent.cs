namespace Eaat.Contracts;

public class OrderPlacedEvent
{
    public Guid OrderId { get; set; }
    public Guid RestaurantId { get; set; }
    public string Address { get; set; } = string.Empty;
    public DateTime OccurredAtUtc { get; set; }
}
