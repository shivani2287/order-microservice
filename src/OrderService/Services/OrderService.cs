using OrderService.Data;
using OrderService.Events;
using OrderService.Models;

namespace OrderService.Services;

// ── Interface ──────────────────────────────────────────────────────────────
public interface IOrderService
{
    Task<IEnumerable<OrderSummaryResponse>> GetAllOrdersAsync(CancellationToken ct = default);
    Task<OrderResponse?> GetOrderAsync(Guid id, CancellationToken ct = default);
    Task<OrderResponse> CreateOrderAsync(CreateOrderRequest request, CancellationToken ct = default);
    Task<OrderResponse?> UpdateOrderAsync(Guid id, UpdateOrderRequest request, CancellationToken ct = default);
    Task<bool> CancelOrderAsync(Guid id, CancellationToken ct = default);
}

// ── Implementation ─────────────────────────────────────────────────────────
public class OrderService(
    IOrderRepository repository,
    IServiceBusPublisher publisher,
    ILogger<OrderService> logger) : IOrderService
{
    public Task<IEnumerable<OrderSummaryResponse>> GetAllOrdersAsync(CancellationToken ct = default)
        => repository.GetAllAsync(ct);

    public async Task<OrderResponse?> GetOrderAsync(Guid id, CancellationToken ct = default)
    {
        var order = await repository.GetByIdAsync(id, ct);
        return order is null ? null : MapToResponse(order);
    }

    public async Task<OrderResponse> CreateOrderAsync(CreateOrderRequest request, CancellationToken ct = default)
    {
        // Map request → domain model
        var order = new Order
        {
            CustomerId = request.CustomerId,
            Notes = request.Notes,
            Items = request.Items.Select(i => new OrderItem
            {
                ProductId = i.ProductId,
                ProductName = i.ProductName,
                Quantity = i.Quantity,
                UnitPrice = i.UnitPrice
            }).ToList()
        };

        var created = await repository.CreateAsync(order, ct);
        logger.LogInformation("Order {OrderId} created for customer {CustomerId}", created.Id, created.CustomerId);

        // Publish OrderCreated event to Service Bus
        await publisher.PublishAsync(new OrderCreatedEvent(
            created.Id,
            created.CustomerId,
            created.TotalAmount,
            created.CreatedAt));

        return MapToResponse(created);
    }

    public async Task<OrderResponse?> UpdateOrderAsync(Guid id, UpdateOrderRequest request, CancellationToken ct = default)
    {
        var order = await repository.GetByIdAsync(id, ct);
        if (order is null) return null;

        var previousStatus = order.Status;
        order.Status = request.Status;
        order.Notes = request.Notes ?? order.Notes;

        var updated = await repository.UpdateAsync(order, ct);
        logger.LogInformation("Order {OrderId} status changed from {Old} to {New}", id, previousStatus, request.Status);

        // Publish status change event
        await publisher.PublishAsync(new OrderStatusChangedEvent(
            updated.Id,
            previousStatus.ToString(),
            updated.Status.ToString(),
            DateTime.UtcNow));

        return MapToResponse(updated);
    }

    public async Task<bool> CancelOrderAsync(Guid id, CancellationToken ct = default)
    {
        var order = await repository.GetByIdAsync(id, ct);
        if (order is null) return false;

        if (order.Status == OrderStatus.Shipped || order.Status == OrderStatus.Delivered)
            throw new InvalidOperationException($"Cannot cancel order in status {order.Status}");

        order.Status = OrderStatus.Cancelled;
        await repository.UpdateAsync(order, ct);
        logger.LogInformation("Order {OrderId} cancelled", id);

        return true;
    }

    // ── Mapping ────────────────────────────────────────────────────────────
    private static OrderResponse MapToResponse(Order order) => new(
        order.Id,
        order.CustomerId,
        order.Status.ToString(),
        order.Items.Select(i => new OrderItemResponse(
            i.Id,
            i.ProductId,
            i.ProductName,
            i.Quantity,
            i.UnitPrice,
            i.Quantity * i.UnitPrice)).ToList(),
        order.TotalAmount,
        order.CreatedAt,
        order.UpdatedAt,
        order.Notes);
}
