using Eaat.Contracts;
using Eaat.OrderService.Persistence;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using System.Text;
using System.Text.Json;

namespace Eaat.OrderService.Messaging;

public class ClaimWorker : BackgroundService
{
    private readonly IRabbitMqConnection _rabbitMq;
    private readonly IServiceProvider _serviceProvider;

    public ClaimWorker(IRabbitMqConnection rabbitMq, IServiceProvider serviceProvider)
    {
        _rabbitMq = rabbitMq;
        _serviceProvider = serviceProvider;
    }

    protected override Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var channel = _rabbitMq.Connection.CreateModel();
        channel.BasicQos(0, 1, false); // Behandl kun ét bud ad gangen!
        channel.QueueDeclare("delivery.claim.queue", true, false, false);

        var consumer = new EventingBasicConsumer(channel);
        consumer.Received += async (model, ea) =>
        {
            var body = ea.Body.ToArray();
            var attempt = JsonSerializer.Deserialize<DeliveryClaimAttempt>(Encoding.UTF8.GetString(body));

            using var scope = _serviceProvider.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<OrderContext>();

            var delivery = await context.Deliveries.FindAsync(attempt.DeliveryId);
            bool success = false;

            // Logik: Først-til-mølle
            if (delivery != null && delivery.Status == "Offered")
            {
                delivery.Status = "Claimed";
                delivery.ClaimedByCourierId = attempt.CourierId;
                success = true;
                await context.SaveChangesAsync();
            }

            // Send svar direkte tilbage til kureren
            var response = JsonSerializer.Serialize(new DeliveryClaimResult(attempt.DeliveryId, success));
            var props = channel.CreateBasicProperties();
            props.CorrelationId = ea.BasicProperties.CorrelationId;

            channel.BasicPublish("", ea.BasicProperties.ReplyTo, props, Encoding.UTF8.GetBytes(response));
            channel.BasicAck(ea.DeliveryTag, false);
        };

        channel.BasicConsume("delivery.claim.queue", false, consumer);
        return Task.CompletedTask;
    }
}