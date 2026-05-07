using RabbitMQ.Client;

namespace Eaat.CourierService.Messaging;
public class RabbitMqConnection : IRabbitMqConnection
{
    public IConnection Connection { get; }

    public RabbitMqConnection()
    {
        var factory = new ConnectionFactory() { HostName = "localhost" };
        Connection = factory.CreateConnection();
    }

    public void Dispose()
    {
        Connection.Dispose();
    }
}