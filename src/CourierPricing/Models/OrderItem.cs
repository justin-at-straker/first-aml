namespace CourierPricing.Models;

public sealed record OrderItem(OrderItemType Type, decimal Cost);
