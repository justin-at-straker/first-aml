using CourierPricing.Interfaces;
using CourierPricing.Models;

namespace CourierPricing.Pricing;

public sealed class SizeParcelPricingRule : IParcelPricingRule
{
    public OrderItemType ItemType { get; }
    public decimal? MaxDimensionExclusiveCm { get; }
    public decimal FixedCost { get; }

    public SizeParcelPricingRule(OrderItemType itemType, decimal? maxDimensionExclusiveCm, decimal fixedCost)
    {
        if (maxDimensionExclusiveCm is <= 0)
            throw new ArgumentOutOfRangeException(nameof(maxDimensionExclusiveCm), "Maximum dimension must be greater than zero.");
        if (fixedCost < 0)
            throw new ArgumentOutOfRangeException(nameof(fixedCost), "Fixed cost cannot be negative.");

        ItemType = itemType;
        MaxDimensionExclusiveCm = maxDimensionExclusiveCm;
        FixedCost = fixedCost;
    }

    public OrderItem? TryCalculate(Parcel parcel)
    {
        ArgumentNullException.ThrowIfNull(parcel);

        if (MaxDimensionExclusiveCm is not null && parcel.MaxDimensionCm >= MaxDimensionExclusiveCm.Value)
            return null;

        return new OrderItem(ItemType, FixedCost);
    }
}
