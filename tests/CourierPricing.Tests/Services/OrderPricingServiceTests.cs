using CourierPricing.Interfaces;
using CourierPricing.Models;
using CourierPricing.Pricing;
using CourierPricing.Services;

namespace CourierPricing.Tests.Services;

public sealed class OrderPricingServiceTests
{
    private readonly OrderPricingService _service = new();

    [Theory]
    [InlineData(1, 1, 1)]
    [InlineData(5, 8, 9)]
    [InlineData(9.99, 9.99, 9.99)]
    public void CalculateOrderCost_SmallParcel_ReturnsSmallParcelAt3Dollars(
        decimal length, decimal width, decimal height)
    {
        var order = new Order([new Parcel(length, width, height)]);

        var quote = _service.CalculateOrderCost(order);

        var item = Assert.Single(quote.Items);
        Assert.Equal(OrderItemType.SmallParcel, item.Type);
        Assert.Equal(3m, item.Cost);
        Assert.Equal(3m, quote.TotalCost);
    }

    [Theory]
    [InlineData(10, 1, 1)]
    [InlineData(1, 10, 1)]
    [InlineData(1, 1, 10)]
    [InlineData(25, 30, 40)]
    [InlineData(49.99, 49.99, 49.99)]
    public void CalculateOrderCost_MediumParcel_ReturnsMediumParcelAt8Dollars(
        decimal length, decimal width, decimal height)
    {
        var order = new Order([new Parcel(length, width, height)]);

        var quote = _service.CalculateOrderCost(order);

        var item = Assert.Single(quote.Items);
        Assert.Equal(OrderItemType.MediumParcel, item.Type);
        Assert.Equal(8m, item.Cost);
        Assert.Equal(8m, quote.TotalCost);
    }

    [Theory]
    [InlineData(50, 1, 1)]
    [InlineData(1, 50, 1)]
    [InlineData(1, 1, 50)]
    [InlineData(75, 60, 80)]
    [InlineData(99.99, 99.99, 99.99)]
    public void CalculateOrderCost_LargeParcel_ReturnsLargeParcelAt15Dollars(
        decimal length, decimal width, decimal height)
    {
        var order = new Order([new Parcel(length, width, height)]);

        var quote = _service.CalculateOrderCost(order);

        var item = Assert.Single(quote.Items);
        Assert.Equal(OrderItemType.LargeParcel, item.Type);
        Assert.Equal(15m, item.Cost);
        Assert.Equal(15m, quote.TotalCost);
    }

    [Theory]
    [InlineData(100, 1, 1)]
    [InlineData(1, 100, 1)]
    [InlineData(1, 1, 100)]
    [InlineData(100, 100, 100)]
    [InlineData(250, 10, 5)]
    public void CalculateOrderCost_XLParcel_ReturnsXLParcelAt25Dollars(
        decimal length, decimal width, decimal height)
    {
        var order = new Order([new Parcel(length, width, height)]);

        var quote = _service.CalculateOrderCost(order);

        var item = Assert.Single(quote.Items);
        Assert.Equal(OrderItemType.XLParcel, item.Type);
        Assert.Equal(25m, item.Cost);
        Assert.Equal(25m, quote.TotalCost);
    }

    [Fact]
    public void CalculateOrderCost_MultipleParcelsOfAllSizes_ReturnsIndividualItemsAndTotalCost()
    {
        var order = new Order([
            new Parcel(5, 5, 5),
            new Parcel(10, 20, 30),
            new Parcel(50, 40, 20),
            new Parcel(100, 10, 10)
        ]);

        var quote = _service.CalculateOrderCost(order);

        Assert.Equal(
            [
                new OrderItem(OrderItemType.SmallParcel, 3m),
                new OrderItem(OrderItemType.MediumParcel, 8m),
                new OrderItem(OrderItemType.LargeParcel, 15m),
                new OrderItem(OrderItemType.XLParcel, 25m)
            ],
            quote.Items);
        Assert.Equal(51m, quote.TotalCost);
    }

    [Fact]
    public void CalculateOrderCost_MultipleParcelsOfSameSize_PricesEachParcelIndividually()
    {
        var order = new Order([
            new Parcel(3, 4, 5),
            new Parcel(9, 9, 9),
            new Parcel(15, 20, 25),
            new Parcel(49, 10, 10),
            new Parcel(10, 10, 10)
        ]);

        var quote = _service.CalculateOrderCost(order);

        Assert.Equal(5, quote.Items.Count);
        Assert.Equal(2, quote.Items.Count(i => i.Type == OrderItemType.SmallParcel && i.Cost == 3m));
        Assert.Equal(3, quote.Items.Count(i => i.Type == OrderItemType.MediumParcel && i.Cost == 8m));
        Assert.Equal(30m, quote.TotalCost);
    }

    [Fact]
    public void CalculateOrderCost_EmptyOrder_ReturnsNoItemsAndZeroTotal()
    {
        var order = new Order([]);

        var quote = _service.CalculateOrderCost(order);

        Assert.Empty(quote.Items);
        Assert.Equal(0m, quote.TotalCost);
    }

    [Fact]
    public void CalculateOrderCost_RulesInReverseOrder_StillSelectsCheapestOption()
    {
        var reversedRules = DefaultPricingRules.Create().Reverse();
        var service = new OrderPricingService(reversedRules);
        var order = new Order([new Parcel(5, 5, 5)]);

        var quote = service.CalculateOrderCost(order);

        var item = Assert.Single(quote.Items);
        Assert.Equal(OrderItemType.SmallParcel, item.Type);
        Assert.Equal(3m, item.Cost);
    }

    [Fact]
    public void CalculateOrderCost_OverlappingRules_SelectsCheapestApplicableRule()
    {
        IParcelPricingRule[] rules =
        [
            new SizeParcelPricingRule(OrderItemType.SmallParcel, maxDimensionExclusiveCm: 10m, fixedCost: 12m),
            new SizeParcelPricingRule(OrderItemType.MediumParcel, maxDimensionExclusiveCm: 50m, fixedCost: 7m)
        ];
        var service = new OrderPricingService(rules);
        var order = new Order([new Parcel(5, 5, 5)]);

        var quote = service.CalculateOrderCost(order);

        var item = Assert.Single(quote.Items);
        Assert.Equal(OrderItemType.MediumParcel, item.Type);
        Assert.Equal(7m, item.Cost);
        Assert.Equal(7m, quote.TotalCost);
    }

    [Fact]
    public void CalculateOrderCost_NoApplicableRule_ThrowsInvalidOperationException()
    {
        IParcelPricingRule[] rules =
        [
            new SizeParcelPricingRule(OrderItemType.SmallParcel, maxDimensionExclusiveCm: 10m, fixedCost: 3m)
        ];
        var service = new OrderPricingService(rules);
        var order = new Order([new Parcel(20, 20, 20)]);

        Assert.Throws<InvalidOperationException>(() => service.CalculateOrderCost(order));
    }

    [Fact]
    public void CalculateOrderCost_NullOrder_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => _service.CalculateOrderCost(null!));
    }

    [Theory]
    [InlineData(0, 5, 5)]
    [InlineData(-1, 5, 5)]
    [InlineData(5, 0, 5)]
    [InlineData(5, -1, 5)]
    [InlineData(5, 5, 0)]
    [InlineData(5, 5, -1)]
    public void Parcel_NonPositiveDimensions_ThrowsArgumentOutOfRangeException(
        decimal length, decimal width, decimal height)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new Parcel(length, width, height));
    }

    [Fact]
    public void Order_NullParcels_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => new Order(null!));
    }

    [Fact]
    public void Order_ContainsNullParcel_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() => new Order([new Parcel(1, 1, 1), null!]));
    }

    [Fact]
    public void Constructor_EmptyRules_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() => new OrderPricingService([]));
    }
}
