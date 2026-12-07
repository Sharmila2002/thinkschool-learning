using OrderApi.Models;
using OrderApi.Repositories;
using OrderApi.Services;
using Xunit;

namespace OrderApi.Tests;

public class OrderServiceTests
{
    [Fact]
    public async Task CreateOrder_InvalidCustomer_ThrowsException()
    {
        var repository = new FakeOrderRepository();
        var service = new OrderService(repository);

        var request = new CreateOrderRequest { CustomerId = 1 };

        await Assert.ThrowsAsync<ArgumentException>(
            () => service.CreateOrderAsync(request, CancellationToken.None));
    }

    [Fact]
    public async Task CreateOrder_InsufficientStock_ThrowsException()
    {
        var repository = new FakeOrderRepository
        {
            Customer = new Customer { Id = 1, IsActive = true },
            Products =
            [
                new Product
                {
                    Id = 1,
                    Name = "Laptop",
                    Price = 100,
                    StockQuantity = 2,
                    IsActive = true
                }
            ]
        };

        var service = new OrderService(repository);

        var request = new CreateOrderRequest
        {
            CustomerId = 1,
            Items = [new CreateOrderLineRequest { ProductId = 1, Quantity = 5 }]
        };

        await Assert.ThrowsAsync<ArgumentException>(
            () => service.CreateOrderAsync(request, CancellationToken.None));
    }

    [Fact]
    public async Task CreateOrder_ValidOrder_CalculatesTotal()
    {
        var repository = new FakeOrderRepository
        {
            Customer = new Customer
            {
                Id = 1,
                FirstName = "Test",
                LastName = "User",
                Email = "test@example.com",
                IsActive = true
            },
            Products =
            [
                new Product
                {
                    Id = 1,
                    Name = "Book",
                    Price = 10,
                    StockQuantity = 10,
                    IsActive = true,
                    IsTaxable = true
                }
            ]
        };

        var service = new OrderService(repository);

        var request = new CreateOrderRequest
        {
            CustomerId = 1,
            Items = [new CreateOrderLineRequest { ProductId = 1, Quantity = 2 }]
        };

        var order = await service.CreateOrderAsync(
            request, CancellationToken.None);

        Assert.Equal(20m, order.SubTotal);
        Assert.Equal(1.65m, order.TaxAmount);
        Assert.Equal(31.64m, order.TotalAmount);
        Assert.Single(order.OrderItems);
    }
}

public class FakeOrderRepository : IOrderRepository
{
    public Customer? Customer { get; set; }
    public List<Product> Products { get; set; } = [];

    public Task<Customer?> GetCustomerAsync(
        int id, CancellationToken cancellationToken)
        => Task.FromResult(Customer);

    public Task<List<Product>> GetProductsAsync(
        List<int> ids, CancellationToken cancellationToken)
        => Task.FromResult(Products.Where(p => ids.Contains(p.Id)).ToList());

    public Task<Coupon?> GetCouponAsync(
        string code, CancellationToken cancellationToken)
        => Task.FromResult<Coupon?>(null);

    public Task SaveOrderAsync(
        Order order,
        Customer customer,
        List<Product> products,
        Coupon? coupon,
        CancellationToken cancellationToken)
        => Task.CompletedTask;
}