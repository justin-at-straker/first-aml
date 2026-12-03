using CourierPricing.Interfaces;
using CourierPricing.Models;

namespace CourierPricing.Pricing;

public static class DefaultPricingRules
{
    private const decimal StandardOverweightChargePerKg = 2m;
    private const decimal HeavyOverweightChargePerKg = 1m;

    public static IReadOnlyList<IParcelPricingRule> Create() =>
    [
        new SizeParcelPricingRule(
            OrderItemType.SmallParcel,
            maxDimensionExclusiveCm: 10m,
            fixedCost: 3m,
            weightLimitKg: 1m,
            overweightChargePerKg: StandardOverweightChargePerKg),
        new SizeParcelPricingRule(
            OrderItemType.MediumParcel,
            maxDimensionExclusiveCm: 50m,
            fixedCost: 8m,
            weightLimitKg: 3m,
            overweightChargePerKg: StandardOverweightChargePerKg),
        new SizeParcelPricingRule(
            OrderItemType.LargeParcel,
            maxDimensionExclusiveCm: 100m,
            fixedCost: 15m,
            weightLimitKg: 6m,
            overweightChargePerKg: StandardOverweightChargePerKg),
        new SizeParcelPricingRule(
            OrderItemType.XLParcel,
            maxDimensionExclusiveCm: null,
            fixedCost: 25m,
            weightLimitKg: 10m,
            overweightChargePerKg: StandardOverweightChargePerKg),
        new SizeParcelPricingRule(
            OrderItemType.HeavyParcel,
            maxDimensionExclusiveCm: null,
            fixedCost: 50m,
            weightLimitKg: 50m,
            overweightChargePerKg: HeavyOverweightChargePerKg)
    ];

    public static IReadOnlyList<IOrderPricingModifier> CreateOrderModifiers() =>
    [
        new ParcelDiscountModifier(),
        new SpeedyShippingModifier()
    ];
}
