using CourierPricing.Models;
using CourierPricing.Pricing;

namespace CourierPricing.Tests.Pricing;

public sealed class SpeedyShippingModifierTests
{
    private readonly SpeedyShippingModifier _modifier = new();

    [Fact]
    public void CalculateAdjustments_SpeedyShippingDisabled_ReturnsNoItems()
    {
        var order = new Order([new Parcel(5, 5, 5)], isSpeedyShipping: false);
        OrderItem[] currentItems = [new(OrderItemType.SmallParcel, 3m)];

        var adjustments = _modifier.CalculateAdjustments(order, currentItems).ToList();

        Assert.Empty(adjustments);
    }

    [Fact]
    public void CalculateAdjustments_SpeedyShippingEnabled_ReturnsSpeedyItemEqualToCurrentTotal()
    {
        var order = new Order([new Parcel(5, 5, 5), new Parcel(20, 20, 20)], isSpeedyShipping: true);
        OrderItem[] currentItems =
        [
            new(OrderItemType.SmallParcel, 3m),
            new(OrderItemType.MediumParcel, 8m)
        ];

        var adjustment = Assert.Single(_modifier.CalculateAdjustments(order, currentItems));
        Assert.Equal(new OrderItem(OrderItemType.SpeedyShipping, 11m), adjustment);
    }

    [Fact]
    public void CalculateAdjustments_SpeedyShippingEnabledWithNoItems_ReturnsNoItems()
    {
        var order = new Order([], isSpeedyShipping: true);

        var adjustments = _modifier.CalculateAdjustments(order, []).ToList();

        Assert.Empty(adjustments);
    }

    [Fact]
    public void CalculateAdjustments_NullOrder_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => _modifier.CalculateAdjustments(null!, []).ToList());
    }

    [Fact]
    public void CalculateAdjustments_NullCurrentItems_ThrowsArgumentNullException()
    {
        var order = new Order([]);

        Assert.Throws<ArgumentNullException>(() => _modifier.CalculateAdjustments(order, null!).ToList());
    }
}
