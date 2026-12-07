using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using OrderApi.Data;
using OrderApi.Models;
using Xunit;

namespace OrderApi.Tests;

public class OrderApiIntegrationTests
    : IClassFixture<OrderApiFactory>
{
    private readonly HttpClient _client;
    private readonly OrderApiFactory _factory;

    public OrderApiIntegrationTests(OrderApiFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task CreateOrder_ValidRequest_ReturnsCreated()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();

        db.Customers.Add(new Customer
        {
            Id = 1,
            FirstName = "Test",
            LastName = "User",
            Email = "test@example.com",
            IsActive = true
        });

        db.Products.Add(new Product
        {
            Id = 1,
            Name = "Book",
            Price = 10,
            StockQuantity = 10,
            IsActive = true,
            IsTaxable = true
        });

        await db.SaveChangesAsync();

        var request = new CreateOrderRequest
        {
            CustomerId = 1,
            Items =
            [
                new CreateOrderLineRequest
                {
                    ProductId = 1,
                    Quantity = 2
                }
            ]
        };

        var response = await _client.PostAsJsonAsync(
            "/api/orders", request);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }
}

public class OrderApiFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(
        Microsoft.AspNetCore.Hosting.IWebHostBuilder builder)
    {
        builder.ConfigureServices(services =>
        {
            services.RemoveAll<ApplicationDbContext>();
            services.RemoveAll<DbContextOptions<ApplicationDbContext>>();

            services.AddDbContext<ApplicationDbContext>(options =>
                options.UseSqlite("Data Source=integration-test.db"));
        });
    }
}