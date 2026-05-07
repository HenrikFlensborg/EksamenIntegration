using RabbitMQ.Client;

namespace Eaat.OrderService.Messaging;

public interface IRabbitMqConnection
{
    IConnection Connection { get; }
}
