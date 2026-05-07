using Eaat.Contracts;
using Eaat.CourierService.Domain;
using Eaat.CourierService.Persistence;
using Microsoft.EntityFrameworkCore;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using System.Text;
using System.Text.Json;

namespace Eaat.CourierService.Messaging;

public class OfferConsumer : BackgroundService
{
    private readonly IRabbitMqConnection _rabbitMqConnection;
    private readonly IServiceProvider _serviceProvider;
    private IModel _channel;
    private string _queueName;

    public OfferConsumer(IRabbitMqConnection rabbitMqConnection, IServiceProvider serviceProvider)
    {
        _rabbitMqConnection = rabbitMqConnection;
        _serviceProvider = serviceProvider;

        _channel = _rabbitMqConnection.Connection.CreateModel();
        _channel.ExchangeDeclare("eaat.events", ExchangeType.Topic, durable: true);

        // Vi laver en anonym kø til denne kurer-instans
        _queueName = _channel.QueueDeclare().QueueName;

        // Vi lytter efter alle tilbud om levering
        _channel.QueueBind(
    queue: _queueName,
    exchange: "eaat.events",
    routingKey: "delivery.offered");
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var consumer = new EventingBasicConsumer(_channel);
        consumer.Received += async (model, ea) =>
        {
            var body = ea.Body.ToArray();
            var message = Encoding.UTF8.GetString(body);
            var offer = JsonSerializer.Deserialize<DeliveryOfferedEvent>(message);

            using var scope = _serviceProvider.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<CourierContext>();

            // Gem kun hvis vi ikke kender den i forvejen
            if (!await context.AvailableDeliveries.AnyAsync(d => d.DeliveryId == offer.DeliveryId))
            {
                context.AvailableDeliveries.Add(new AvailableDelivery
                {
                    DeliveryId = offer.DeliveryId,
                    OrderId = offer.OrderId
                });
                await context.SaveChangesAsync();
            }
        };

        _channel.BasicConsume(_queueName, true, consumer);
        await Task.CompletedTask;
    }
}