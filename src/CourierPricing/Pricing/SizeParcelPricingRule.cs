using CourierPricing.Interfaces;
using CourierPricing.Models;

namespace CourierPricing.Pricing;

public sealed class SizeParcelPricingRule : IParcelPricingRule
{
    public OrderItemType ItemType { get; }
    public decimal? MaxDimensionExclusiveCm { get; }
    public decimal FixedCost { get; }
    public decimal? WeightLimitKg { get; }
    public decimal OverweightChargePerKg { get; }

    public SizeParcelPricingRule(
        OrderItemType itemType,
        decimal? maxDimensionExclusiveCm,
        decimal fixedCost,
        decimal? weightLimitKg = null,
        decimal overweightChargePerKg = 0m)
    {
        if (maxDimensionExclusiveCm is <= 0)
            throw new ArgumentOutOfRangeException(nameof(maxDimensionExclusiveCm), "Maximum dimension must be greater than zero.");
        if (fixedCost < 0)
            throw new ArgumentOutOfRangeException(nameof(fixedCost), "Fixed cost cannot be negative.");
        if (weightLimitKg is < 0)
            throw new ArgumentOutOfRangeException(nameof(weightLimitKg), "Weight limit cannot be negative.");
        if (overweightChargePerKg < 0)
            throw new ArgumentOutOfRangeException(nameof(overweightChargePerKg), "Overweight charge per kg cannot be negative.");

        ItemType = itemType;
        MaxDimensionExclusiveCm = maxDimensionExclusiveCm;
        FixedCost = fixedCost;
        WeightLimitKg = weightLimitKg;
        OverweightChargePerKg = overweightChargePerKg;
    }

    public OrderItem? TryCalculate(Parcel parcel)
    {
        ArgumentNullException.ThrowIfNull(parcel);

        if (MaxDimensionExclusiveCm is not null && parcel.MaxDimensionCm >= MaxDimensionExclusiveCm.Value)
            return null;

        var cost = FixedCost + CalculateOverweightCharge(parcel.WeightKg);
        return new OrderItem(ItemType, cost);
    }

    private decimal CalculateOverweightCharge(decimal weightKg)
    {
        if (WeightLimitKg is null || weightKg <= WeightLimitKg.Value || OverweightChargePerKg == 0m)
            return 0m;

        var billableOverweightKg = Math.Ceiling(weightKg - WeightLimitKg.Value);
        return billableOverweightKg * OverweightChargePerKg;
    }
}
