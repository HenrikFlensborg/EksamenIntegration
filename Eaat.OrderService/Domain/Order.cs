using System.ComponentModel.DataAnnotations;

namespace Eaat.OrderService.Domain;

public class Order
{
    public Guid Id { get; set; }
    [Required]
    public Guid RestaurantId { get; set; }
    public Guid CustomerId { get; set; }
    [Required]
    public string Address { get; set; } = string.Empty;
    public OrderState State { get; set; }
    public DateTime CreatedAt { get; set; }
}