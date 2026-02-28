using Moq;
using OrderService.Data;
using OrderService.Events;
using OrderService.Models;
using Microsoft.Extensions.Logging;

namespace OrderService.Tests;

public class OrderServiceTests
{
    private readonly Mock<IOrderRepository> _repoMock = new();
    private readonly Mock<IServiceBusPublisher> _publisherMock = new();
    private readonly Mock<ILogger<Services.OrderService>> _loggerMock = new();
    private readonly Services.OrderService _sut;

    public OrderServiceTests()
    {
        _sut = new Services.OrderService(_repoMock.Object, _publisherMock.Object, _loggerMock.Object);
    }

    // ── CreateOrder ────────────────────────────────────────────────────────

    [Fact]
    public async Task CreateOrderAsync_ValidRequest_ReturnsOrderResponse()
    {
        // Arrange
        var request = new CreateOrderRequest(
            CustomerId: "CUST-001",
            Items: [new("PROD-1", "Widget", 2, 29.99m)],
            Notes: "Test order");

        _repoMock.Setup(r => r.CreateAsync(It.IsAny<Order>(), default))
            .ReturnsAsync((Order o, CancellationToken _) => o);

        _publisherMock.Setup(p => p.PublishAsync(It.IsAny<OrderCreatedEvent>(), default))
            .Returns(Task.CompletedTask);

        // Act
        var result = await _sut.CreateOrderAsync(request);

        // Assert
        Assert.NotNull(result);
        Assert.Equal("CUST-001", result.CustomerId);
        Assert.Equal("Pending", result.Status);
        Assert.Single(result.Items);
        Assert.Equal(59.98m, result.TotalAmount);

        _publisherMock.Verify(p => p.PublishAsync(It.IsAny<OrderCreatedEvent>(), default), Times.Once);
    }

    [Fact]
    public async Task CreateOrderAsync_PublishesOrderCreatedEvent()
    {
        // Arrange
        var request = new CreateOrderRequest("CUST-002", [new("P1", "Gadget", 1, 100m)], null);

        _repoMock.Setup(r => r.CreateAsync(It.IsAny<Order>(), default))
            .ReturnsAsync((Order o, CancellationToken _) => o);

        // Act
        await _sut.CreateOrderAsync(request);

        // Assert — verifies event was published with correct customer
        _publisherMock.Verify(p => p.PublishAsync(
            It.Is<OrderCreatedEvent>(e => e.CustomerId == "CUST-002"),
            default), Times.Once);
    }

    // ── GetOrder ───────────────────────────────────────────────────────────

    [Fact]
    public async Task GetOrderAsync_NonExistentId_ReturnsNull()
    {
        // Arrange
        _repoMock.Setup(r => r.GetByIdAsync(It.IsAny<Guid>(), default))
            .ReturnsAsync((Order?)null);

        // Act
        var result = await _sut.GetOrderAsync(Guid.NewGuid());

        // Assert
        Assert.Null(result);
    }

    [Fact]
    public async Task GetOrderAsync_ExistingOrder_ReturnsOrderResponse()
    {
        // Arrange
        var order = new Order
        {
            Id = Guid.NewGuid(),
            CustomerId = "CUST-003",
            Status = OrderStatus.Confirmed,
            Items = [new OrderItem { ProductId = "P1", ProductName = "Item", Quantity = 1, UnitPrice = 50m }]
        };

        _repoMock.Setup(r => r.GetByIdAsync(order.Id, default)).ReturnsAsync(order);

        // Act
        var result = await _sut.GetOrderAsync(order.Id);

        // Assert
        Assert.NotNull(result);
        Assert.Equal("Confirmed", result.Status);
        Assert.Equal(50m, result.TotalAmount);
    }

    // ── CancelOrder ────────────────────────────────────────────────────────

    [Theory]
    [InlineData(OrderStatus.Shipped)]
    [InlineData(OrderStatus.Delivered)]
    public async Task CancelOrderAsync_ShippedOrDelivered_ThrowsInvalidOperation(OrderStatus status)
    {
        // Arrange
        var order = new Order { Status = status, Items = [] };
        _repoMock.Setup(r => r.GetByIdAsync(It.IsAny<Guid>(), default)).ReturnsAsync(order);

        // Act & Assert
        await Assert.ThrowsAsync<InvalidOperationException>(() => _sut.CancelOrderAsync(Guid.NewGuid()));
    }

    [Fact]
    public async Task CancelOrderAsync_PendingOrder_ReturnsTrueAndCancels()
    {
        // Arrange
        var order = new Order { Status = OrderStatus.Pending, Items = [] };
        _repoMock.Setup(r => r.GetByIdAsync(It.IsAny<Guid>(), default)).ReturnsAsync(order);
        _repoMock.Setup(r => r.UpdateAsync(It.IsAny<Order>(), default)).ReturnsAsync(order);

        // Act
        var result = await _sut.CancelOrderAsync(Guid.NewGuid());

        // Assert
        Assert.True(result);
        Assert.Equal(OrderStatus.Cancelled, order.Status);
    }
}
