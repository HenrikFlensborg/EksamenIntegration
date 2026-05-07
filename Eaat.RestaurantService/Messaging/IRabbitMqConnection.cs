using RabbitMQ.Client;

namespace Eaat.RestaurantService.Messaging;

public interface IRabbitMqConnection
{
    IConnection Connection { get; }
}