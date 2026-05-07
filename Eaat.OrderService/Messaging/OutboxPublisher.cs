using Eaat.OrderService.Persistence;
using Microsoft.EntityFrameworkCore;
using RabbitMQ.Client;
using System.Text;

namespace Eaat.OrderService.Messaging;

public class OutboxPublisher : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly IRabbitMqConnection _rabbitMqConnection;
    private readonly ILogger<OutboxPublisher> _logger;

    public OutboxPublisher(
        IServiceProvider serviceProvider,
        IRabbitMqConnection rabbitMqConnection,
        ILogger<OutboxPublisher> logger)
    {
        _serviceProvider = serviceProvider;
        _rabbitMqConnection = rabbitMqConnection;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var channel = _rabbitMqConnection.Connection.CreateModel();

        while (!stoppingToken.IsCancellationRequested)
        {
            using (var scope = _serviceProvider.CreateScope())
            {
                var context = scope.ServiceProvider.GetRequiredService<OrderContext>();

                var messages = await context.OutboxMessages
                    .Where(m => m.ProcessedAtUtc == null)
                    .OrderBy(m => m.OccurredAtUtc)
                    .ToListAsync(stoppingToken);

                foreach (var message in messages)
                {
                    try
                    {
                        var body = Encoding.UTF8.GetBytes(message.Payload);

                        channel.BasicPublish(
                            exchange: "eaat.events",
                            routingKey: message.RoutingKey,
                            basicProperties: null,
                            body: body);

                        message.ProcessedAtUtc = DateTime.UtcNow;
                        _logger.LogInformation($"Published outbox message {message.Id} to RabbitMQ.");
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, $"Failed to publish message {message.Id}");
                    }
                }

                if (messages.Any())
                {
                    await context.SaveChangesAsync(stoppingToken);
                }
            }

            await Task.Delay(2000, stoppingToken);
        }
    }
}
