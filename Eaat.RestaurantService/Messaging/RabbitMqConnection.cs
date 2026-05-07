using RabbitMQ.Client;

namespace Eaat.RestaurantService.Messaging;

public class RabbitMqConnection : IRabbitMqConnection, IDisposable
{
    public IConnection Connection { get; }

    public RabbitMqConnection(IConfiguration configuration)
    {
        var factory = new ConnectionFactory
        {
            HostName = configuration["RabbitMQ:Host"] ?? "localhost"
        };
        Connection = factory.CreateConnection();
    }

    public void Dispose() => Connection?.Dispose();
}