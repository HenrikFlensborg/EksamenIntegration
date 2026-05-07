namespace Eaat.Contracts;

public class DeliveryOfferedEvent
{
    public Guid DeliveryId { get; set; }
    public Guid OrderId { get; set; }
}
