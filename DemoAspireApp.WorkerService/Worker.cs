using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using System.Text.Json;

namespace DemoAspireApp.WorkerService;

public class Worker(IConnection messagingConnection, ILogger<Worker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await using var channel = await messagingConnection.CreateChannelAsync(cancellationToken: stoppingToken);
        await channel.QueueDeclareAsync("taskQueue", durable: true, exclusive: false, autoDelete: false,
            cancellationToken: stoppingToken);
        await channel.BasicQosAsync(prefetchSize: 0, prefetchCount: 10, global: false,
            cancellationToken: stoppingToken);

        var consumer = new AsyncEventingBasicConsumer(channel);
        consumer.ReceivedAsync += async (_, delivery) =>
        {
            ContainerCreatedMessage? message;
            try
            {
                message = JsonSerializer.Deserialize<ContainerCreatedMessage>(delivery.Body.Span);
            }
            catch (JsonException exception)
            {
                logger.LogWarning(exception, "Rejecting malformed container-created message {DeliveryTag}", delivery.DeliveryTag);
                await channel.BasicRejectAsync(delivery.DeliveryTag, requeue: false, cancellationToken: stoppingToken);
                return;
            }

            if (string.IsNullOrWhiteSpace(message?.ContainerName))
            {
                logger.LogWarning("Rejecting container-created message {DeliveryTag}: ContainerName is required", delivery.DeliveryTag);
                await channel.BasicRejectAsync(delivery.DeliveryTag, requeue: false, cancellationToken: stoppingToken);
                return;
            }

            try
            {
                logger.LogInformation("Received container-created message for {ContainerName}", message.ContainerName);
                await Task.Delay(3000, stoppingToken); // Simulate processing time
                logger.LogInformation("Processed container-created message for {ContainerName}", message.ContainerName);
                await channel.BasicAckAsync(delivery.DeliveryTag, multiple: false, cancellationToken: stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                // Closing the channel requeues messages that have not been acknowledged.
            }
        };

        channel.CallbackExceptionAsync += (_, args) =>
        {
            logger.LogError(args.Exception, "Container-created message consumer callback failed");
            return Task.CompletedTask;
        };

        await channel.BasicConsumeAsync("taskQueue", autoAck: false, consumer, cancellationToken: stoppingToken);

        try
        {
            await Task.Delay(Timeout.Infinite, stoppingToken);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Normal worker shutdown; dispose the consumer channel.
        }
    }

    public record ContainerCreatedMessage(string ContainerName);
}
