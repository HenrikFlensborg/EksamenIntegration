using Eaat.Contracts;
using Eaat.RestaurantService.Domain;
using Eaat.RestaurantService.Persistence;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using Microsoft.EntityFrameworkCore;
using System.Text;
using System.Text.Json;

namespace Eaat.RestaurantService.Messaging;

public class OrderPlacedConsumer : BackgroundService
{
    private readonly IRabbitMqConnection _rabbitMqConnection;
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<OrderPlacedConsumer> _logger;
    private IModel _channel;
    private string _queueName;

    public OrderPlacedConsumer(
        IRabbitMqConnection rabbitMqConnection,
        IServiceProvider serviceProvider,
        ILogger<OrderPlacedConsumer> logger)
    {
        _rabbitMqConnection = rabbitMqConnection;
        _serviceProvider = serviceProvider;
        _logger = logger;

        _channel = _rabbitMqConnection.Connection.CreateModel();

        // Vi lader RabbitMQ lave et tilfældigt kø-navn til os, og binder den til exchange
        _queueName = _channel.QueueDeclare().QueueName;
        _channel.QueueBind(
            queue: _queueName,
            exchange: "eaat.events",
            routingKey: "order.placed.#"); // '#' fanger alle restaurant-ID'er
    }

    protected override Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var consumer = new EventingBasicConsumer(_channel);

        consumer.Received += async (model, ea) =>
        {
            var body = ea.Body.ToArray();
            var message = Encoding.UTF8.GetString(body);
            var orderEvent = JsonSerializer.Deserialize<OrderPlacedEvent>(message);

            if (orderEvent != null)
            {
                using var scope = _serviceProvider.CreateScope();
                var context = scope.ServiceProvider.GetRequiredService<RestaurantContext>();

                // IDEMPOTENCY CHECK: Findes ordren allerede i vores database?
                bool exists = await context.IncomingOrders.AnyAsync(o => o.OrderId == orderEvent.OrderId);

                if (exists)
                {
                    _logger.LogWarning($"Ordre {orderEvent.OrderId} findes allerede. Ignorerer duplikat.");
                }
                else
                {
                    context.IncomingOrders.Add(new IncomingOrder
                    {
                        OrderId = orderEvent.OrderId,
                        Address = orderEvent.Address,
                        ReceivedAtUtc = DateTime.UtcNow,
                        Status = "Pending"
                    });

                    await context.SaveChangesAsync();
                    _logger.LogInformation($"Ny ordre modtaget: {orderEvent.OrderId}");
                }
            }

            // MANUAL ACKNOWLEDGEMENT - Vi bekræfter først overfor RabbitMQ, NÅR data er gemt
            _channel.BasicAck(deliveryTag: ea.DeliveryTag, multiple: false);
        };

        // autoAck er sat til false (Lektion 11)
        _channel.BasicConsume(queue: _queueName, autoAck: false, consumer: consumer);

        return Task.CompletedTask;
    }

    public override void Dispose()
    {
        _channel?.Dispose();
        base.Dispose();
    }
}