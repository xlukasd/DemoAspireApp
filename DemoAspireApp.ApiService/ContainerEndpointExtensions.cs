using Azure.Storage.Blobs;
using RabbitMQ.Client;
using System.Text.Json;

namespace DemoAspireApp.ApiService
{
    internal static class ContainerEndpointExtensions
    {
        internal static void MapContainerEndpoints(this WebApplication app)
        {
            app.MapGet("/containers", async (BlobServiceClient blobServiceClient) =>
            {
                var containers = new List<Container>();

                await foreach (var containerItem in blobServiceClient.GetBlobContainersAsync())
                {
                    containers.Add(new Container(containerItem.Name));
                }
                return containers;
            })
                .WithName("GetContainers");

            app.MapPost("/containers", async (BlobServiceClient blobServiceClient, IConnection messagingConnection, Container container, CancellationToken cancellationToken) =>
            {
                var response = await blobServiceClient.CreateBlobContainerAsync(container.Name.ToLowerInvariant(), cancellationToken: cancellationToken);

                var publishContainerCreatedMessage = new { ContainerName = response.Value.Name };

                await using var channel = await messagingConnection.CreateChannelAsync(
                    new CreateChannelOptions(publisherConfirmationsEnabled: true, publisherConfirmationTrackingEnabled: true),
                    cancellationToken);

                await channel.QueueDeclareAsync("taskQueue", durable: true, exclusive: false, autoDelete: false,
                    cancellationToken: cancellationToken);

                await channel.BasicPublishAsync(
                    exchange: string.Empty,
                    routingKey: "taskQueue",
                    mandatory: true,
                    basicProperties: new BasicProperties { ContentType = "application/json", Persistent = true },
                    body: JsonSerializer.SerializeToUtf8Bytes(publishContainerCreatedMessage),
                    cancellationToken: cancellationToken);

                return Results.Created($"/containers/{container.Name}", new Container(response.Value.Name));
            })
                .WithName("CreateContainer");
        }
    }

    public record Container(string Name);
}
