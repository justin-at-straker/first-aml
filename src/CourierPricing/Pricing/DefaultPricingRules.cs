using CourierPricing.Interfaces;
using CourierPricing.Models;

namespace CourierPricing.Pricing;

public static class DefaultPricingRules
{
    public static IReadOnlyList<IParcelPricingRule> Create() =>
    [
        new SizeParcelPricingRule(OrderItemType.SmallParcel, maxDimensionExclusiveCm: 10m, fixedCost: 3m),
        new SizeParcelPricingRule(OrderItemType.MediumParcel, maxDimensionExclusiveCm: 50m, fixedCost: 8m),
        new SizeParcelPricingRule(OrderItemType.LargeParcel, maxDimensionExclusiveCm: 100m, fixedCost: 15m),
        new SizeParcelPricingRule(OrderItemType.XLParcel, maxDimensionExclusiveCm: null, fixedCost: 25m)
    ];

    public static IReadOnlyList<IOrderPricingModifier> CreateOrderModifiers() =>
    [
        new SpeedyShippingModifier()
    ];
}
