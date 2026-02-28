using Microsoft.EntityFrameworkCore;
using OrderService.Models;

namespace OrderService.Data;

// ── Interface ──────────────────────────────────────────────────────────────
public interface IOrderRepository
{
    Task<IEnumerable<OrderSummaryResponse>> GetAllAsync(CancellationToken ct = default);
    Task<Order?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<Order> CreateAsync(Order order, CancellationToken ct = default);
    Task<Order> UpdateAsync(Order order, CancellationToken ct = default);
    Task<bool> DeleteAsync(Guid id, CancellationToken ct = default);
    Task<bool> ExistsAsync(Guid id, CancellationToken ct = default);
}

// ── Implementation ─────────────────────────────────────────────────────────
public class OrderRepository(OrderDbContext db) : IOrderRepository
{
    public async Task<IEnumerable<OrderSummaryResponse>> GetAllAsync(CancellationToken ct = default)
        => await db.Orders
            .AsNoTracking()
            .OrderByDescending(o => o.CreatedAt)
            .Select(o => new OrderSummaryResponse(
                o.Id,
                o.CustomerId,
                o.Status.ToString(),
                o.Items.Sum(i => i.Quantity * i.UnitPrice),
                o.CreatedAt))
            .ToListAsync(ct);

    public async Task<Order?> GetByIdAsync(Guid id, CancellationToken ct = default)
        => await db.Orders
            .Include(o => o.Items)
            .FirstOrDefaultAsync(o => o.Id == id, ct);

    public async Task<Order> CreateAsync(Order order, CancellationToken ct = default)
    {
        db.Orders.Add(order);
        await db.SaveChangesAsync(ct);
        return order;
    }

    public async Task<Order> UpdateAsync(Order order, CancellationToken ct = default)
    {
        order.UpdatedAt = DateTime.UtcNow;
        db.Orders.Update(order);
        await db.SaveChangesAsync(ct);
        return order;
    }

    public async Task<bool> DeleteAsync(Guid id, CancellationToken ct = default)
    {
        var order = await db.Orders.FindAsync([id], ct);
        if (order is null) return false;
        db.Orders.Remove(order);
        await db.SaveChangesAsync(ct);
        return true;
    }

    public async Task<bool> ExistsAsync(Guid id, CancellationToken ct = default)
        => await db.Orders.AnyAsync(o => o.Id == id, ct);
}
