using Microsoft.EntityFrameworkCore;
using OrderApi.Data;
using OrderApi.Models;

namespace OrderApi.Repositories;

public class OrderRepository : IOrderRepository
{
    private readonly ApplicationDbContext _db;

    public OrderRepository(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<Customer?> GetCustomerAsync(
        int customerId, CancellationToken cancellationToken)
    {
        return await _db.Customers
            .FirstOrDefaultAsync(c => c.Id == customerId, cancellationToken);
    }

    public async Task<List<Product>> GetProductsAsync(
        List<int> productIds, CancellationToken cancellationToken)
    {
        return await _db.Products
            .Where(p => productIds.Contains(p.Id))
            .ToListAsync(cancellationToken);
    }

    public async Task<Coupon?> GetCouponAsync(
        string code, CancellationToken cancellationToken)
    {
        return await _db.Coupons
            .FirstOrDefaultAsync(c => c.Code == code, cancellationToken);
    }

    public async Task SaveOrderAsync(
        Order order,
        Customer customer,
        List<Product> products,
        Coupon? coupon,
        CancellationToken cancellationToken)
    {
        await using var transaction =
            await _db.Database.BeginTransactionAsync(cancellationToken);

        _db.Orders.Add(order);

        customer.OrderCount++;
        customer.LastOrderDate = DateTime.UtcNow;

        if (coupon != null)
            coupon.UsageCount++;

        await _db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }
}