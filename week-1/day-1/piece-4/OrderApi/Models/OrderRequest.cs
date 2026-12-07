using System.ComponentModel.DataAnnotations;

namespace OrderApi.Models;

public class CreateOrderRequest
{
    [Range(1, int.MaxValue)]
    public int CustomerId { get; set; }

    [Required, MinLength(1), MaxLength(50)]
    public List<CreateOrderLineRequest> Items { get; set; } = [];

    public string? CouponCode { get; set; }
    public string? ShippingMethod { get; set; }
    public string? ShippingAddress { get; set; }
    public string? ShippingCity { get; set; }
    public string? ShippingPostalCode { get; set; }
    public string? PaymentMethod { get; set; }
}

public class CreateOrderLineRequest
{
    [Range(1, int.MaxValue)]
    public int ProductId { get; set; }

    [Range(1, 100)]
    public int Quantity { get; set; }

    public decimal? RequestedPrice { get; set; }
}