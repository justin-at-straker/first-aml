using CourierPricing.Interfaces;
using CourierPricing.Models;

namespace CourierPricing.Pricing;

public sealed class SpeedyShippingModifier : IOrderPricingModifier
{
    public IEnumerable<OrderItem> CalculateAdjustments(Order order, IReadOnlyList<OrderItem> currentItems)
    {
        ArgumentNullException.ThrowIfNull(order);
        ArgumentNullException.ThrowIfNull(currentItems);

        if (!order.IsSpeedyShipping || currentItems.Count == 0)
            yield break;

        var currentTotal = currentItems.Sum(item => item.Cost);
        if (currentTotal <= 0m)
            yield break;

        yield return new OrderItem(OrderItemType.SpeedyShipping, currentTotal);
    }
}
