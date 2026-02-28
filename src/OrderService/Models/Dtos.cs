namespace OrderService.Models;

// ── Request DTOs ───────────────────────────────────────────────────────────

public record CreateOrderRequest(
    string CustomerId,
    List<OrderItemRequest> Items,
    string? Notes);

public record OrderItemRequest(
    string ProductId,
    string ProductName,
    int Quantity,
    decimal UnitPrice);

public record UpdateOrderRequest(
    OrderStatus Status,
    string? Notes);

// ── Response DTOs ──────────────────────────────────────────────────────────

public record OrderResponse(
    Guid Id,
    string CustomerId,
    string Status,
    List<OrderItemResponse> Items,
    decimal TotalAmount,
    DateTime CreatedAt,
    DateTime? UpdatedAt,
    string? Notes);

public record OrderItemResponse(
    Guid Id,
    string ProductId,
    string ProductName,
    int Quantity,
    decimal UnitPrice,
    decimal LineTotal);

public record OrderSummaryResponse(
    Guid Id,
    string CustomerId,
    string Status,
    decimal TotalAmount,
    DateTime CreatedAt);
