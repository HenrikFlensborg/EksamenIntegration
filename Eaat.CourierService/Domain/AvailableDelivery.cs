namespace Eaat.CourierService.Domain;

public class AvailableDelivery
{
    public Guid DeliveryId { get; set; }
    public Guid OrderId { get; set; }
    public string Status { get; set; } = "Available"; // Kan være: Available, Won, Lost
}
