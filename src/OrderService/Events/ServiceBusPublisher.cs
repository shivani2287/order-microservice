using Azure.Messaging.ServiceBus;
using System.Text.Json;

namespace OrderService.Events;

// ── Event contracts ────────────────────────────────────────────────────────

public record OrderCreatedEvent(
    Guid OrderId,
    string CustomerId,
    decimal TotalAmount,
    DateTime CreatedAt);

public record OrderStatusChangedEvent(
    Guid OrderId,
    string PreviousStatus,
    string NewStatus,
    DateTime ChangedAt);

// ── Publisher interface ────────────────────────────────────────────────────

public interface IServiceBusPublisher
{
    Task PublishAsync<T>(T @event, CancellationToken ct = default) where T : class;
}

// ── Implementation ─────────────────────────────────────────────────────────

public class ServiceBusPublisher : IServiceBusPublisher, IAsyncDisposable
{
    private readonly ServiceBusClient _client;
    private readonly ILogger<ServiceBusPublisher> _logger;

    // Topic names — could move to config/constants
    private static readonly Dictionary<Type, string> TopicMap = new()
    {
        [typeof(OrderCreatedEvent)] = "order-created",
        [typeof(OrderStatusChangedEvent)] = "order-status-changed"
    };

    public ServiceBusPublisher(IConfiguration config, ILogger<ServiceBusPublisher> logger)
    {
        _logger = logger;
        var connectionString = config["AzureServiceBus:ConnectionString"]
            ?? throw new InvalidOperationException("AzureServiceBus:ConnectionString is not configured");
        _client = new ServiceBusClient(connectionString);
    }

    public async Task PublishAsync<T>(T @event, CancellationToken ct = default) where T : class
    {
        if (!TopicMap.TryGetValue(typeof(T), out var topicName))
            throw new InvalidOperationException($"No topic mapped for event type {typeof(T).Name}");

        await using var sender = _client.CreateSender(topicName);

        var payload = JsonSerializer.Serialize(@event);
        var message = new ServiceBusMessage(payload)
        {
            ContentType = "application/json",
            Subject = typeof(T).Name,
            MessageId = Guid.NewGuid().ToString()
        };

        await sender.SendMessageAsync(message, ct);
        _logger.LogInformation("Published {EventType} to topic '{Topic}'", typeof(T).Name, topicName);
    }

    public async ValueTask DisposeAsync() => await _client.DisposeAsync();
}
