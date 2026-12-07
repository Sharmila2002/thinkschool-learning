using OrderApi.Models;
using OrderApi.Repositories;
using OrderApi.Services;
using Xunit;

namespace OrderApi.Tests;

public class OrderServiceTests
{
    private static OrderService CreateService(IOrderRepository repository)
        => new(repository, [new CouponDiscountStrategy(), new VipDiscountStrategy()]);

    [Fact]
    public async Task CreateOrder_InvalidCustomer_ThrowsException()
    {
        var repository = new FakeOrderRepository();
        var service = CreateService(repository);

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

        var service = CreateService(repository);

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

        var service = CreateService(repository);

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

    // Test: validation rejects orders with negative quantity
    [Fact]
    public async Task CreateOrder_NegativeQuantity_ThrowsArgumentException()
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
                    IsActive = true
                }
            ]
        };

        var service = CreateService(repository);

        var request = new CreateOrderRequest
        {
            CustomerId = 1,
            Items = [new CreateOrderLineRequest { ProductId = 1, Quantity = -1 }]
        };

        await Assert.ThrowsAsync<ArgumentException>(
            () => service.CreateOrderAsync(request, CancellationToken.None));
    }
    // Test: validation rejects orders with zero quantity
    [Fact]
    public async Task CreateOrder_ZeroQuantity_ThrowsArgumentException()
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
                    IsActive = true
                }
            ]
        };

        var service = CreateService(repository);

        var request = new CreateOrderRequest
        {
            CustomerId = 1,
            Items = [new CreateOrderLineRequest { ProductId = 1, Quantity = 0 }]
        };

        await Assert.ThrowsAsync<ArgumentException>(
            () => service.CreateOrderAsync(request, CancellationToken.None));
    }
    // Test: validation rejects orders containing inactive products
    [Fact]
    public async Task CreateOrder_InactiveProduct_ThrowsArgumentException()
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
                    IsActive = false
                }
            ]
        };

        var service = CreateService(repository);

        var request = new CreateOrderRequest
        {
            CustomerId = 1,
            Items = [new CreateOrderLineRequest { ProductId = 1, Quantity = 1 }]
        };

        await Assert.ThrowsAsync<ArgumentException>(
            () => service.CreateOrderAsync(request, CancellationToken.None));
    }
}

public class FakeOrderRepository : IOrderRepository
{
    public Customer? Customer { get; set; }
    public List<Product> Products { get; set; } = [];
    public Coupon? Coupon { get; set; }

    public Task<Customer?> GetCustomerAsync(
        int id, CancellationToken cancellationToken)
        => Task.FromResult(Customer);

    public Task<List<Product>> GetProductsAsync(
        List<int> ids, CancellationToken cancellationToken)
        => Task.FromResult(Products.Where(p => ids.Contains(p.Id)).ToList());

    public Task<Coupon?> GetCouponAsync(
        string code, CancellationToken cancellationToken)
        => Task.FromResult(Coupon);

    public Task SaveOrderAsync(
        Order order,
        Customer customer,
        List<Product> products,
        Coupon? coupon,
        CancellationToken cancellationToken)
        => Task.CompletedTask;
}