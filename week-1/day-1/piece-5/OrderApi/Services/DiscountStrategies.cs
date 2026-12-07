using OrderApi.Models;

namespace OrderApi.Services;

public interface IDiscountStrategy
{
    decimal CalculateDiscount(decimal subTotal, Customer customer, Coupon? coupon);
}

/// <summary>
/// Applies an already-validated coupon. Percentage coupons use a percent of the
/// subtotal; any other type is a fixed amount. The coupon discount never exceeds the subtotal.
/// </summary>
public class CouponDiscountStrategy : IDiscountStrategy
{
    public decimal CalculateDiscount(decimal subTotal, Customer customer, Coupon? coupon)
    {
        if (coupon == null)
            return 0;

        var discount = coupon.DiscountType == "Percentage"
            ? subTotal * coupon.DiscountValue / 100
            : coupon.DiscountValue;

        return Math.Min(discount, subTotal);
    }
}

/// <summary>
/// VIP customers get 3% off when the subtotal is at least 200.
/// </summary>
public class VipDiscountStrategy : IDiscountStrategy
{
    private const decimal MinimumSubTotal = 200;
    private const decimal Rate = 0.03m;

    public decimal CalculateDiscount(decimal subTotal, Customer customer, Coupon? coupon)
        => customer.IsVip && subTotal >= MinimumSubTotal ? subTotal * Rate : 0;
}
