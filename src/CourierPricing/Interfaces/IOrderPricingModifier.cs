using CourierPricing.Models;

namespace CourierPricing.Interfaces;

public interface IOrderPricingModifier
{
    IEnumerable<OrderItem> CalculateAdjustments(Order order, IReadOnlyList<OrderItem> currentItems);
}
