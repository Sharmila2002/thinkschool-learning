using OrderApi.Models;

namespace OrderApi.Repositories;

public interface IOrderRepository
{
    Task<Customer?> GetCustomerAsync(int customerId, CancellationToken cancellationToken);

    Task<List<Product>> GetProductsAsync(List<int> productIds, CancellationToken cancellationToken);

    Task<Coupon?> GetCouponAsync(string code, CancellationToken cancellationToken);

    Task SaveOrderAsync(
        Order order,
        Customer customer,
        List<Product> products,
        Coupon? coupon,
        CancellationToken cancellationToken);
}