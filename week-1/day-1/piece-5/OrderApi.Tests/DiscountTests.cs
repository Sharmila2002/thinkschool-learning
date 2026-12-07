using OrderApi.Models;
using OrderApi.Services;
using Xunit;

namespace OrderApi.Tests;

public class CouponDiscountStrategyTests
{
    private readonly CouponDiscountStrategy _strategy = new();
    private readonly Customer _customer = new();

    [Fact]
    public void NoCoupon_ReturnsZero()
        => Assert.Equal(0m, _strategy.CalculateDiscount(150m, _customer, null));

    [Fact]
    public void PercentageCoupon_ReturnsPercentOfSubTotal()
    {
        var coupon = new Coupon { DiscountType = "Percentage", DiscountValue = 10m };

        Assert.Equal(15m, _strategy.CalculateDiscount(150m, _customer, coupon));
    }

    [Fact]
    public void FixedCoupon_ReturnsFixedAmount()
    {
        var coupon = new Coupon { DiscountType = "Fixed", DiscountValue = 20m };

        Assert.Equal(20m, _strategy.CalculateDiscount(150m, _customer, coupon));
    }

    [Fact]
    public void FixedCoupon_LargerThanSubTotal_IsCappedAtSubTotal()
    {
        var coupon = new Coupon { DiscountType = "Fixed", DiscountValue = 500m };

        Assert.Equal(100m, _strategy.CalculateDiscount(100m, _customer, coupon));
    }

    [Fact]
    public void PercentageCoupon_Over100Percent_IsCappedAtSubTotal()
    {
        var coupon = new Coupon { DiscountType = "Percentage", DiscountValue = 150m };

        Assert.Equal(100m, _strategy.CalculateDiscount(100m, _customer, coupon));
    }

    [Fact]
    public void UnrecognisedDiscountType_IsTreatedAsFixedAmount()
    {
        // Existing behavior: only the exact string "Percentage" is a percentage.
        var coupon = new Coupon { DiscountType = "percentage", DiscountValue = 10m };

        Assert.Equal(10m, _strategy.CalculateDiscount(150m, _customer, coupon));
    }
}

public class VipDiscountStrategyTests
{
    private readonly VipDiscountStrategy _strategy = new();

    [Fact]
    public void Vip_AtThreshold_Gets3Percent()
        => Assert.Equal(6m, _strategy.CalculateDiscount(200m, new Customer { IsVip = true }, null));

    [Fact]
    public void Vip_AboveThreshold_Gets3Percent()
        => Assert.Equal(15m, _strategy.CalculateDiscount(500m, new Customer { IsVip = true }, null));

    [Fact]
    public void Vip_BelowThreshold_GetsNothing()
        => Assert.Equal(0m, _strategy.CalculateDiscount(199.99m, new Customer { IsVip = true }, null));

    [Fact]
    public void NonVip_GetsNothing()
        => Assert.Equal(0m, _strategy.CalculateDiscount(500m, new Customer { IsVip = false }, null));
}

public class OrderServiceDiscountTests
{
    private static OrderService CreateService(FakeOrderRepository repository)
        => new(repository, [new CouponDiscountStrategy(), new VipDiscountStrategy()]);

    // Subtotal = 2 x 100 = 200, non-taxable, so totals are easy to check.
    private static FakeOrderRepository CreateRepository(bool isVip, Coupon? coupon = null) => new()
    {
        Customer = new Customer { Id = 1, IsActive = true, IsVip = isVip },
        Products =
        [
            new Product
            {
                Id = 1,
                Name = "Widget",
                Price = 100,
                StockQuantity = 10,
                IsActive = true,
                IsTaxable = false
            }
        ],
        Coupon = coupon
    };

    private static CreateOrderRequest CreateRequest(string? couponCode = null) => new()
    {
        CustomerId = 1,
        CouponCode = couponCode,
        Items = [new CreateOrderLineRequest { ProductId = 1, Quantity = 2 }]
    };

    private static Coupon ValidCoupon(string type, decimal value) => new()
    {
        Code = "SAVE",
        IsActive = true,
        ExpiryDate = DateTime.UtcNow.AddDays(1),
        DiscountType = type,
        DiscountValue = value
    };

    [Fact]
    public async Task NoCoupon_NonVip_HasNoDiscount()
    {
        var order = await CreateService(CreateRepository(isVip: false))
            .CreateOrderAsync(CreateRequest(), CancellationToken.None);

        Assert.Equal(0m, order.DiscountAmount);
        Assert.Equal(200m, order.TotalAmount);
    }

    [Fact]
    public async Task VipOnly_Applies3Percent()
    {
        var order = await CreateService(CreateRepository(isVip: true))
            .CreateOrderAsync(CreateRequest(), CancellationToken.None);

        Assert.Equal(6m, order.DiscountAmount);
        Assert.Equal(194m, order.TotalAmount);
    }

    [Fact]
    public async Task CouponAndVip_AreAddedTogether()
    {
        var repository = CreateRepository(isVip: true, ValidCoupon("Percentage", 10m));

        var order = await CreateService(repository)
            .CreateOrderAsync(CreateRequest("SAVE"), CancellationToken.None);

        Assert.Equal(26m, order.DiscountAmount); // 20 coupon + 6 VIP
        Assert.Equal(174m, order.TotalAmount);
        Assert.Equal("SAVE", order.CouponCode);
    }

    [Fact]
    public async Task CouponPlusVip_ExceedingSubTotal_IsCappedAtSubTotal()
    {
        // Neither discount alone exceeds the subtotal (198 coupon, 6 VIP),
        // but together they would (204 > 200), so the total cap must apply.
        var repository = CreateRepository(isVip: true, ValidCoupon("Fixed", 198m));

        var order = await CreateService(repository)
            .CreateOrderAsync(CreateRequest("SAVE"), CancellationToken.None);

        Assert.Equal(200m, order.DiscountAmount);
        Assert.Equal(9.99m, order.TotalAmount); // 0 taxable + 0 tax + 9.99 shipping
    }

    [Fact]
    public async Task OversizedCouponPlusVip_IsCappedAtSubTotal()
    {
        // Coupon alone is capped at 200; adding VIP (6) must not push it past the subtotal.
        var repository = CreateRepository(isVip: true, ValidCoupon("Fixed", 1000m));

        var order = await CreateService(repository)
            .CreateOrderAsync(CreateRequest("SAVE"), CancellationToken.None);

        Assert.Equal(200m, order.DiscountAmount);
        Assert.Equal(9.99m, order.TotalAmount);
    }

    [Fact]
    public async Task ExpiredCoupon_Throws()
    {
        var coupon = ValidCoupon("Fixed", 10m);
        coupon.ExpiryDate = DateTime.UtcNow.AddDays(-1);

        await Assert.ThrowsAsync<ArgumentException>(() =>
            CreateService(CreateRepository(isVip: false, coupon))
                .CreateOrderAsync(CreateRequest("SAVE"), CancellationToken.None));
    }

    [Fact]
    public async Task UnknownCouponCode_Throws()
    {
        await Assert.ThrowsAsync<ArgumentException>(() =>
            CreateService(CreateRepository(isVip: false, coupon: null))
                .CreateOrderAsync(CreateRequest("NOPE"), CancellationToken.None));
    }
}
