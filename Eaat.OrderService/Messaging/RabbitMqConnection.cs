using RabbitMQ.Client;

namespace Eaat.OrderService.Messaging;

public class RabbitMqConnection : IRabbitMqConnection, IDisposable
{
    public IConnection Connection { get; }

    public RabbitMqConnection(IConfiguration configuration)
    {
        var factory = new ConnectionFactory
        {
            HostName = configuration["RabbitMQ:Host"] ?? "localhost"
        };

        // Opretter forbindelsen til RabbitMQ
        Connection = factory.CreateConnection();

        // Sikrer at exchange og queue findes i RabbitMQ ved opstart
        using var channel = Connection.CreateModel();

        channel.ExchangeDeclare(
            exchange: "eaat.events",
            type: "topic",
            durable: true);

        channel.QueueDeclare(
            queue: "delivery.claim.queue",
            durable: true,
            exclusive: false,
            autoDelete: false);
    }

    public void Dispose()
    {
        Connection?.Dispose();
    }
}