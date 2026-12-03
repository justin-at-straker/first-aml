using CourierPricing.Models;
using CourierPricing.Pricing;

namespace CourierPricing.Tests.Pricing;

public sealed class SizeParcelPricingRuleTests
{
    [Fact]
    public void TryCalculate_ParcelBelowMaxDimension_ReturnsOrderItem()
    {
        var rule = new SizeParcelPricingRule(OrderItemType.SmallParcel, maxDimensionExclusiveCm: 10m, fixedCost: 3m);

        var result = rule.TryCalculate(new Parcel(9.99m, 5m, 1m));

        Assert.Equal(new OrderItem(OrderItemType.SmallParcel, 3m), result);
    }

    [Fact]
    public void TryCalculate_ParcelAtOrAboveMaxDimension_ReturnsNull()
    {
        var rule = new SizeParcelPricingRule(OrderItemType.SmallParcel, maxDimensionExclusiveCm: 10m, fixedCost: 3m);

        var result = rule.TryCalculate(new Parcel(10m, 5m, 1m));

        Assert.Null(result);
    }

    [Fact]
    public void TryCalculate_UnboundedRule_AppliesToAnyParcelSize()
    {
        var rule = new SizeParcelPricingRule(OrderItemType.XLParcel, maxDimensionExclusiveCm: null, fixedCost: 25m);

        var result = rule.TryCalculate(new Parcel(500m, 200m, 150m));

        Assert.Equal(new OrderItem(OrderItemType.XLParcel, 25m), result);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-10)]
    public void Constructor_NonPositiveMaxDimension_ThrowsArgumentOutOfRangeException(decimal maxDimension)
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => new SizeParcelPricingRule(OrderItemType.SmallParcel, maxDimension, fixedCost: 3m));
    }

    [Fact]
    public void Constructor_NegativeFixedCost_ThrowsArgumentOutOfRangeException()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => new SizeParcelPricingRule(OrderItemType.SmallParcel, maxDimensionExclusiveCm: 10m, fixedCost: -1m));
    }

    [Fact]
    public void Constructor_NegativeWeightLimit_ThrowsArgumentOutOfRangeException()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => new SizeParcelPricingRule(OrderItemType.SmallParcel, maxDimensionExclusiveCm: 10m, fixedCost: 3m, weightLimitKg: -1m, overweightChargePerKg: 2m));
    }

    [Fact]
    public void Constructor_NegativeOverweightCharge_ThrowsArgumentOutOfRangeException()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => new SizeParcelPricingRule(OrderItemType.SmallParcel, maxDimensionExclusiveCm: 10m, fixedCost: 3m, weightLimitKg: 1m, overweightChargePerKg: -2m));
    }

    [Fact]
    public void TryCalculate_ParcelWithinWeightLimit_AppliesNoOverweightCharge()
    {
        var rule = new SizeParcelPricingRule(OrderItemType.SmallParcel, maxDimensionExclusiveCm: 10m, fixedCost: 3m, weightLimitKg: 1m, overweightChargePerKg: 2m);

        var result = rule.TryCalculate(new Parcel(5m, 5m, 5m, weightKg: 1m));

        Assert.Equal(new OrderItem(OrderItemType.SmallParcel, 3m), result);
    }

    [Fact]
    public void TryCalculate_ParcelWithFractionalOverweight_RoundsUpToWholeKg()
    {
        var rule = new SizeParcelPricingRule(OrderItemType.SmallParcel, maxDimensionExclusiveCm: 10m, fixedCost: 3m, weightLimitKg: 1m, overweightChargePerKg: 2m);

        var result = rule.TryCalculate(new Parcel(5m, 5m, 5m, weightKg: 1.25m));

        Assert.Equal(new OrderItem(OrderItemType.SmallParcel, 5m), result);
    }
}
