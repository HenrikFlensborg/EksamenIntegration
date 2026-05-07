namespace Eaat.RestaurantService.Integration;

public class OrderServiceClient
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<OrderServiceClient> _logger;

    public OrderServiceClient(HttpClient httpClient, ILogger<OrderServiceClient> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
    }

    public async Task NotifyAcceptedAsync(Guid orderId)
    {
        _logger.LogInformation($"Giver OrderService besked om at ordre {orderId} er accepteret...");

        // Sender en POST request til OrderService
        var response = await _httpClient.PostAsync($"/api/orders/{orderId}/restaurant-accept", null);

        // Kaster en exception, hvis requestet fejler (f.eks. 500 Internal Server Error)
        // Dette udløser Pollys retry-mekanisme!
        response.EnsureSuccessStatusCode();

        _logger.LogInformation($"OrderService bekræftede accept af ordre {orderId}");
    }
}
