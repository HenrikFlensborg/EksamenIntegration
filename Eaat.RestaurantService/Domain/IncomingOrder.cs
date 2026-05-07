namespace Eaat.RestaurantService.Domain;

public class IncomingOrder
{
    public Guid OrderId { get; set; } // Bruger OrderId fra beskeden som Primary Key
    public string Address { get; set; } = string.Empty;
    public DateTime ReceivedAtUtc { get; set; }
    public string Status { get; set; } = "Pending";
}
