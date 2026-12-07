using OrderApi.Models;
using OrderApi.Repositories;

namespace OrderApi.Services;

public class OrderService : IOrderService
{
    private readonly IOrderRepository _repository;
    private readonly IEnumerable<IDiscountStrategy> _discountStrategies;

    public OrderService(
        IOrderRepository repository,
        IEnumerable<IDiscountStrategy> discountStrategies)
    {
        _repository = repository;
        _discountStrategies = discountStrategies;
    }

    public async Task<Order> CreateOrderAsync(
        CreateOrderRequest request,
        CancellationToken cancellationToken)
    {
        if (request.Items == null || request.Items.Count == 0)
            throw new ArgumentException("Order must contain at least one item.");

        var customer = await _repository.GetCustomerAsync(
            request.CustomerId, cancellationToken);

        if (customer == null || !customer.IsActive || customer.CreditHold)
            throw new ArgumentException("Customer is invalid or inactive.");

        var productIds = request.Items.Select(i => i.ProductId).Distinct().ToList();

        var products = await _repository.GetProductsAsync(
            productIds, cancellationToken);

        if (products.Count != productIds.Count)
            throw new ArgumentException("One or more products were not found.");

        decimal subTotal = 0;
        var orderItems = new List<OrderItem>();

        foreach (var item in request.Items)
        {
            if (item.Quantity <= 0)
    throw new ArgumentException("Item quantity must be greater than zero.");

            var product = products.First(p => p.Id == item.ProductId);

            if (!product.IsActive || product.IsDeleted)
                throw new ArgumentException($"Product {product.Name} is unavailable.");

            if (product.StockQuantity < item.Quantity && !product.AllowBackOrder)
                throw new ArgumentException($"Insufficient stock for {product.Name}.");

            var unitPrice = product.Price;

            if (item.RequestedPrice.HasValue)
            {
                if (!customer.IsPriceOverrideAllowed ||
                    item.RequestedPrice.Value <= 0)
                    throw new ArgumentException("Requested price is not allowed.");

                unitPrice = item.RequestedPrice.Value;
            }

            var lineTotal = unitPrice * item.Quantity;
            subTotal += lineTotal;

            orderItems.Add(new OrderItem
            {
                ProductId = product.Id,
                ProductName = product.Name,
                Quantity = item.Quantity,
                UnitPrice = unitPrice,
                LineTotal = lineTotal
            });

            if (!product.AllowBackOrder)
                product.StockQuantity -= item.Quantity;
        }

        Coupon? coupon = null;

        if (!string.IsNullOrWhiteSpace(request.CouponCode))
        {
            coupon = await _repository.GetCouponAsync(
                request.CouponCode, cancellationToken);

            if (coupon == null || !coupon.IsActive ||
                coupon.ExpiryDate < DateTime.UtcNow ||
                subTotal < coupon.MinimumOrderAmount)
                throw new ArgumentException("Coupon is invalid or expired.");
        }

        decimal discount = Math.Min(
            _discountStrategies.Sum(s => s.CalculateDiscount(subTotal, customer, coupon)),
            subTotal);

        decimal taxableAmount = Math.Max(0, subTotal - discount);
        decimal tax = orderItems
            .Where(i => products.First(p => p.Id == i.ProductId).IsTaxable)
            .Sum(i => i.LineTotal) * 0.0825m;

        decimal shipping = taxableAmount >= 75 ? 0 : 9.99m;
        decimal total = Math.Max(0, taxableAmount + tax + shipping);

        var order = new Order
        {
            CustomerId = customer.Id,
            CreatedAt = DateTime.UtcNow,
            Status = "Pending",
            SubTotal = subTotal,
            TaxAmount = tax,
            ShippingAmount = shipping,
            DiscountAmount = discount,
            TotalAmount = total,
            ItemCount = orderItems.Sum(i => i.Quantity),
            CouponCode = coupon?.Code,
            CustomerEmail = customer.Email,
            CustomerName = $"{customer.FirstName} {customer.LastName}",
            ShippingAddress = request.ShippingAddress ?? "",
            ShippingCity = request.ShippingCity ?? "",
            ShippingPostalCode = request.ShippingPostalCode ?? "",
            PaymentMethod = request.PaymentMethod ?? "Not specified",
            OrderItems = orderItems
        };

        await _repository.SaveOrderAsync(
            order, customer, products, coupon, cancellationToken);

        return order;
    }
}
