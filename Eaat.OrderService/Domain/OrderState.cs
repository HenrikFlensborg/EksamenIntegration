namespace Eaat.OrderService.Domain;

public enum OrderState
{
    Placed,
    AcceptedByRestaurant,
    OutForDelivery,
    Delivered,
    Rejected
}
