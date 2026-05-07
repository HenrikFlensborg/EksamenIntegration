using Eaat.Contracts;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using System.Collections.Concurrent;
using System.Text;
using System.Text.Json;

namespace Eaat.CourierService.Messaging;

public class ClaimRequester
{
    private readonly IConnection _connection;
    private readonly string _replyQueueName;
    // Vi bruger en Dictionary til at holde styr på, hvilke svar vi venter på
    private readonly ConcurrentDictionary<string, TaskCompletionSource<DeliveryClaimResult>> _pendingRequests = new();

    public ClaimRequester(IRabbitMqConnection rabbitMq)
    {
        _connection = rabbitMq.Connection;
        var channel = _connection.CreateModel();

        // Lav en midlertidig privat svarkø
        _replyQueueName = channel.QueueDeclare().QueueName;

        var consumer = new EventingBasicConsumer(channel);
        consumer.Received += (model, ea) =>
        {
            var correlationId = ea.BasicProperties.CorrelationId;
            if (_pendingRequests.TryRemove(correlationId, out var tcs))
            {
                var body = ea.Body.ToArray();
                var result = JsonSerializer.Deserialize<DeliveryClaimResult>(Encoding.UTF8.GetString(body));
                tcs.SetResult(result!);
            }
        };
        channel.BasicConsume(_replyQueueName, true, consumer);
    }

    public async Task<DeliveryClaimResult> ClaimAsync(Guid deliveryId, Guid courierId)
    {
        using var channel = _connection.CreateModel();
        var correlationId = Guid.NewGuid().ToString();
        var tcs = new TaskCompletionSource<DeliveryClaimResult>();
        _pendingRequests[correlationId] = tcs;

        var props = channel.CreateBasicProperties();
        props.CorrelationId = correlationId;
        props.ReplyTo = _replyQueueName; // Fortæller hvor svaret skal sendes hen

        var message = JsonSerializer.Serialize(new DeliveryClaimAttempt(deliveryId, courierId));
        channel.BasicPublish("", "delivery.claim.queue", props, Encoding.UTF8.GetBytes(message));

        return await tcs.Task;
    }
}