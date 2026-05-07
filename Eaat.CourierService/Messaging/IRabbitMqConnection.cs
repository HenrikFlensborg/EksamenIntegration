using RabbitMQ.Client;

namespace Eaat.CourierService.Messaging;

public interface IRabbitMqConnection : IDisposable
{
    IConnection Connection { get; }
}
