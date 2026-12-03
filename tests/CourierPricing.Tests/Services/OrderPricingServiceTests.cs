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
            new Parcel(49, 10, 10)
        ]);

        var quote = _service.CalculateOrderCost(order);

        Assert.Equal(4, quote.Items.Count);
        Assert.Equal(2, quote.Items.Count(i => i.Type == OrderItemType.SmallParcel && i.Cost == 3m));
        Assert.Equal(2, quote.Items.Count(i => i.Type == OrderItemType.MediumParcel && i.Cost == 8m));
        Assert.Equal(22m, quote.TotalCost);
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

    [Fact]
    public void Constructor_NullModifiers_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => new OrderPricingService(DefaultPricingRules.Create(), null!));
    }

    [Fact]
    public void Constructor_ContainsNullModifier_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() => new OrderPricingService(DefaultPricingRules.Create(), [null!]));
    }

    [Theory]
    [InlineData(5, 5, 5, OrderItemType.SmallParcel, 3)]
    [InlineData(20, 20, 20, OrderItemType.MediumParcel, 8)]
    [InlineData(60, 60, 60, OrderItemType.LargeParcel, 15)]
    [InlineData(100, 10, 10, OrderItemType.XLParcel, 25)]
    public void CalculateOrderCost_SingleParcelWithSpeedyShipping_DoublesOrderCostAndKeepsParcelCostUnchanged(
        decimal length, decimal width, decimal height, OrderItemType expectedType, decimal expectedParcelCost)
    {
        var order = new Order([new Parcel(length, width, height)], isSpeedyShipping: true);

        var quote = _service.CalculateOrderCost(order);

        Assert.Equal(
            [
                new OrderItem(expectedType, expectedParcelCost),
                new OrderItem(OrderItemType.SpeedyShipping, expectedParcelCost)
            ],
            quote.Items);
        Assert.Equal(expectedParcelCost * 2, quote.TotalCost);
    }

    [Fact]
    public void CalculateOrderCost_MultipleParcelsWithSpeedyShipping_AddsSeparateSpeedyItemAndDoublesTotal()
    {
        Parcel[] parcels =
        [
            new(5, 5, 5),
            new(10, 20, 30),
            new(50, 40, 20),
            new(100, 10, 10)
        ];
        var standardQuote = _service.CalculateOrderCost(new Order(parcels, isSpeedyShipping: false));
        var speedyQuote = _service.CalculateOrderCost(new Order(parcels, isSpeedyShipping: true));

        Assert.Equal(
            [
                new OrderItem(OrderItemType.SmallParcel, 3m),
                new OrderItem(OrderItemType.MediumParcel, 8m),
                new OrderItem(OrderItemType.LargeParcel, 15m),
                new OrderItem(OrderItemType.XLParcel, 25m),
                new OrderItem(OrderItemType.SpeedyShipping, 51m)
            ],
            speedyQuote.Items);
        Assert.Equal(standardQuote.Items, speedyQuote.Items.Where(i => i.Type != OrderItemType.SpeedyShipping));
        Assert.Equal(102m, speedyQuote.TotalCost);
        Assert.Equal(standardQuote.TotalCost * 2, speedyQuote.TotalCost);
    }

    [Fact]
    public void CalculateOrderCost_StandardShippingExplicitlyFalse_DoesNotIncludeSpeedyShippingItem()
    {
        var order = new Order([new Parcel(5, 5, 5)], isSpeedyShipping: false);

        var quote = _service.CalculateOrderCost(order);

        Assert.DoesNotContain(quote.Items, item => item.Type == OrderItemType.SpeedyShipping);
        Assert.Equal(3m, quote.TotalCost);
    }

    [Fact]
    public void CalculateOrderCost_EmptyOrderWithSpeedyShipping_ReturnsNoItemsAndZeroTotal()
    {
        var order = new Order([], isSpeedyShipping: true);

        var quote = _service.CalculateOrderCost(order);

        Assert.Empty(quote.Items);
        Assert.Equal(0m, quote.TotalCost);
    }

    [Theory]
    [InlineData(0.5, 3)]
    [InlineData(1, 3)]
    [InlineData(1.01, 5)]
    [InlineData(1.5, 5)]
    [InlineData(2, 5)]
    [InlineData(2.01, 7)]
    [InlineData(3, 7)]
    [InlineData(5, 11)]
    public void CalculateOrderCost_SmallParcelWithWeight_AppliesOverweightChargeOver1Kg(
        decimal weightKg, decimal expectedCost)
    {
        var order = new Order([new Parcel(5, 5, 5, weightKg)]);

        var quote = _service.CalculateOrderCost(order);

        var item = Assert.Single(quote.Items);
        Assert.Equal(OrderItemType.SmallParcel, item.Type);
        Assert.Equal(expectedCost, item.Cost);
        Assert.Equal(expectedCost, quote.TotalCost);
    }

    [Theory]
    [InlineData(1, 8)]
    [InlineData(3, 8)]
    [InlineData(3.1, 10)]
    [InlineData(4, 10)]
    [InlineData(5, 12)]
    public void CalculateOrderCost_MediumParcelWithWeight_AppliesOverweightChargeOver3Kg(
        decimal weightKg, decimal expectedCost)
    {
        var order = new Order([new Parcel(20, 20, 20, weightKg)]);

        var quote = _service.CalculateOrderCost(order);

        var item = Assert.Single(quote.Items);
        Assert.Equal(OrderItemType.MediumParcel, item.Type);
        Assert.Equal(expectedCost, item.Cost);
        Assert.Equal(expectedCost, quote.TotalCost);
    }

    [Theory]
    [InlineData(6, 15)]
    [InlineData(6.5, 17)]
    [InlineData(7, 17)]
    [InlineData(9, 21)]
    public void CalculateOrderCost_LargeParcelWithWeight_AppliesOverweightChargeOver6Kg(
        decimal weightKg, decimal expectedCost)
    {
        var order = new Order([new Parcel(60, 60, 60, weightKg)]);

        var quote = _service.CalculateOrderCost(order);

        var item = Assert.Single(quote.Items);
        Assert.Equal(OrderItemType.LargeParcel, item.Type);
        Assert.Equal(expectedCost, item.Cost);
        Assert.Equal(expectedCost, quote.TotalCost);
    }

    [Theory]
    [InlineData(10, 25)]
    [InlineData(10.1, 27)]
    [InlineData(11, 27)]
    [InlineData(15, 35)]
    public void CalculateOrderCost_XLParcelWithWeight_AppliesOverweightChargeOver10Kg(
        decimal weightKg, decimal expectedCost)
    {
        var order = new Order([new Parcel(100, 20, 20, weightKg)]);

        var quote = _service.CalculateOrderCost(order);

        var item = Assert.Single(quote.Items);
        Assert.Equal(OrderItemType.XLParcel, item.Type);
        Assert.Equal(expectedCost, item.Cost);
        Assert.Equal(expectedCost, quote.TotalCost);
    }

    [Fact]
    public void CalculateOrderCost_OverweightParcelsWithSpeedyShipping_DoublesTotalIncludingOverweightCharges()
    {
        var order = new Order(
            [
                new Parcel(5, 5, 5, weightKg: 3m),
                new Parcel(20, 20, 20, weightKg: 5m),
                new Parcel(60, 60, 60, weightKg: 6m),
                new Parcel(100, 10, 10, weightKg: 12m)
            ],
            isSpeedyShipping: true);

        var quote = _service.CalculateOrderCost(order);

        Assert.Equal(
            [
                new OrderItem(OrderItemType.SmallParcel, 7m),
                new OrderItem(OrderItemType.MediumParcel, 12m),
                new OrderItem(OrderItemType.LargeParcel, 15m),
                new OrderItem(OrderItemType.XLParcel, 29m),
                new OrderItem(OrderItemType.SpeedyShipping, 63m)
            ],
            quote.Items);
        Assert.Equal(126m, quote.TotalCost);
    }

    [Fact]
    public void CalculateOrderCost_WhenLargerTierIsCheaperDueToWeight_SelectsCheapestOption()
    {
        IParcelPricingRule[] rules =
        [
            new SizeParcelPricingRule(OrderItemType.SmallParcel, maxDimensionExclusiveCm: 10m, fixedCost: 3m, weightLimitKg: 1m, overweightChargePerKg: 5m),
            new SizeParcelPricingRule(OrderItemType.MediumParcel, maxDimensionExclusiveCm: 50m, fixedCost: 8m, weightLimitKg: 3m, overweightChargePerKg: 2m)
        ];
        var service = new OrderPricingService(rules);
        var order = new Order([new Parcel(5, 5, 5, weightKg: 3m)]);

        var quote = service.CalculateOrderCost(order);

        var item = Assert.Single(quote.Items);
        Assert.Equal(OrderItemType.MediumParcel, item.Type);
        Assert.Equal(8m, item.Cost);
    }

    [Fact]
    public void Parcel_NegativeWeight_ThrowsArgumentOutOfRangeException()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new Parcel(5, 5, 5, weightKg: -0.1m));
    }

    [Theory]
    [InlineData(5, 5, 5, 24, OrderItemType.SmallParcel, 49)]
    [InlineData(5, 5, 5, 24.5, OrderItemType.HeavyParcel, 50)]
    [InlineData(5, 5, 5, 25, OrderItemType.HeavyParcel, 50)]
    [InlineData(20, 20, 20, 23, OrderItemType.MediumParcel, 48)]
    [InlineData(20, 20, 20, 25, OrderItemType.HeavyParcel, 50)]
    [InlineData(60, 60, 60, 23, OrderItemType.LargeParcel, 49)]
    [InlineData(60, 60, 60, 24, OrderItemType.HeavyParcel, 50)]
    [InlineData(100, 20, 20, 22, OrderItemType.XLParcel, 49)]
    [InlineData(100, 20, 20, 23, OrderItemType.HeavyParcel, 50)]
    public void CalculateOrderCost_HeavyParcelCrossover_AlwaysSelectsCheapestOption(
        decimal length, decimal width, decimal height, decimal weightKg, OrderItemType expectedType, decimal expectedCost)
    {
        var order = new Order([new Parcel(length, width, height, weightKg)]);

        var quote = _service.CalculateOrderCost(order);

        var item = Assert.Single(quote.Items);
        Assert.Equal(expectedType, item.Type);
        Assert.Equal(expectedCost, item.Cost);
        Assert.Equal(expectedCost, quote.TotalCost);
    }

    [Theory]
    [InlineData(25, 50)]
    [InlineData(50, 50)]
    [InlineData(50.1, 51)]
    [InlineData(51, 51)]
    [InlineData(55, 55)]
    [InlineData(100, 100)]
    public void CalculateOrderCost_HeavyParcelWeightPricing_Charges50UpTo50KgAnd1PerKgOver(
        decimal weightKg, decimal expectedCost)
    {
        var order = new Order([new Parcel(100, 50, 50, weightKg)]);

        var quote = _service.CalculateOrderCost(order);

        var item = Assert.Single(quote.Items);
        Assert.Equal(OrderItemType.HeavyParcel, item.Type);
        Assert.Equal(expectedCost, item.Cost);
        Assert.Equal(expectedCost, quote.TotalCost);
    }

    [Fact]
    public void CalculateOrderCost_HeavyParcelWithSpeedyShipping_DoublesTotalAndPreservesIndividualCosts()
    {
        var order = new Order(
            [
                new Parcel(100, 50, 50, weightKg: 55m),
                new Parcel(5, 5, 5, weightKg: 1m)
            ],
            isSpeedyShipping: true);

        var quote = _service.CalculateOrderCost(order);

        Assert.Equal(
            [
                new OrderItem(OrderItemType.HeavyParcel, 55m),
                new OrderItem(OrderItemType.SmallParcel, 3m),
                new OrderItem(OrderItemType.SpeedyShipping, 58m)
            ],
            quote.Items);
        Assert.Equal(116m, quote.TotalCost);
    }

    [Fact]
    public void CalculateOrderCost_ThreeSmallParcels_AppliesNoDiscount()
    {
        var order = new Order([
            new Parcel(5, 5, 5),
            new Parcel(5, 5, 5),
            new Parcel(5, 5, 5)
        ]);

        var quote = _service.CalculateOrderCost(order);

        Assert.Equal(3, quote.Items.Count);
        Assert.Equal(9m, quote.TotalCost);
    }

    [Fact]
    public void CalculateOrderCost_FourSmallParcelsWithDifferentWeights_AppliesSmallParcelManiaOnCheapest()
    {
        var order = new Order([
            new Parcel(5, 5, 5, weightKg: 1m), // $3
            new Parcel(5, 5, 5, weightKg: 2m), // $5
            new Parcel(5, 5, 5, weightKg: 3m), // $7
            new Parcel(5, 5, 5, weightKg: 4m)  // $9
        ]);

        var quote = _service.CalculateOrderCost(order);

        Assert.Equal(
            [
                new OrderItem(OrderItemType.SmallParcel, 3m),
                new OrderItem(OrderItemType.SmallParcel, 5m),
                new OrderItem(OrderItemType.SmallParcel, 7m),
                new OrderItem(OrderItemType.SmallParcel, 9m),
                new OrderItem(OrderItemType.SmallParcelManiaDiscount, -3m)
            ],
            quote.Items);
        Assert.Equal(21m, quote.TotalCost);
    }

    [Fact]
    public void CalculateOrderCost_EightSmallParcels_GroupsMostExpensiveTogetherToMaximizeSavings()
    {
        var order = new Order([
            new Parcel(5, 5, 5, weightKg: 1m), // $3
            new Parcel(5, 5, 5, weightKg: 1m), // $3
            new Parcel(5, 5, 5, weightKg: 1m), // $3
            new Parcel(5, 5, 5, weightKg: 1m), // $3
            new Parcel(5, 5, 5, weightKg: 3m), // $7
            new Parcel(5, 5, 5, weightKg: 3m), // $7
            new Parcel(5, 5, 5, weightKg: 3m), // $7
            new Parcel(5, 5, 5, weightKg: 3m)  // $7
        ]);

        var quote = _service.CalculateOrderCost(order);

        var discounts = quote.Items.Where(i => i.Type == OrderItemType.SmallParcelManiaDiscount).ToList();
        Assert.Equal(2, discounts.Count);
        Assert.Equal([-3m, -7m], discounts.Select(d => d.Cost).OrderByDescending(c => c));
        Assert.Equal(30m, quote.TotalCost);
    }

    [Fact]
    public void CalculateOrderCost_SixMediumParcelsExample_Saves8And10WhilePreservingIndividualParcelCosts()
    {
        // Step 5 example: 3 x $8 (<=3kg) and 3 x $10 (4kg) medium parcels
        var order = new Order([
            new Parcel(20, 20, 20, weightKg: 3m),
            new Parcel(20, 20, 20, weightKg: 4m),
            new Parcel(20, 20, 20, weightKg: 3m),
            new Parcel(20, 20, 20, weightKg: 4m),
            new Parcel(20, 20, 20, weightKg: 3m),
            new Parcel(20, 20, 20, weightKg: 4m)
        ]);

        var quote = _service.CalculateOrderCost(order);

        var parcelItems = quote.Items.Where(i => i.Type == OrderItemType.MediumParcel).ToList();
        Assert.Equal(6, parcelItems.Count);
        Assert.Equal(3, parcelItems.Count(i => i.Cost == 8m));
        Assert.Equal(3, parcelItems.Count(i => i.Cost == 10m));

        var discountItems = quote.Items.Where(i => i.Type == OrderItemType.MediumParcelManiaDiscount).ToList();
        Assert.Equal(
            [
                new OrderItem(OrderItemType.MediumParcelManiaDiscount, -8m),
                new OrderItem(OrderItemType.MediumParcelManiaDiscount, -10m)
            ],
            discountItems);
        Assert.Equal(36m, quote.TotalCost);
    }

    [Fact]
    public void CalculateOrderCost_FiveMixedParcels_AppliesMixedParcelManiaOnCheapest()
    {
        var order = new Order([
            new Parcel(5, 5, 5, weightKg: 1m),      // Small $3
            new Parcel(20, 20, 20, weightKg: 3m),   // Medium $8
            new Parcel(60, 60, 60, weightKg: 6m),   // Large $15
            new Parcel(100, 20, 20, weightKg: 10m), // XL $25
            new Parcel(100, 50, 50, weightKg: 50m)  // Heavy $50
        ]);

        var quote = _service.CalculateOrderCost(order);

        var discount = Assert.Single(quote.Items, i => i.Type == OrderItemType.MixedParcelManiaDiscount);
        Assert.Equal(-3m, discount.Cost);
        Assert.Equal(98m, quote.TotalCost);
    }

    [Fact]
    public void CalculateOrderCost_TwoSmallAndThreeMedium_SelectsMediumManiaOverMixedMania()
    {
        var order = new Order([
            new Parcel(5, 5, 5),
            new Parcel(5, 5, 5),
            new Parcel(20, 20, 20),
            new Parcel(20, 20, 20),
            new Parcel(20, 20, 20)
        ]);

        var quote = _service.CalculateOrderCost(order);

        var discount = Assert.Single(quote.Items, i => i.Cost < 0m);
        Assert.Equal(OrderItemType.MediumParcelManiaDiscount, discount.Type);
        Assert.Equal(-8m, discount.Cost);
        Assert.Equal(22m, quote.TotalCost);
    }

    [Fact]
    public void CalculateOrderCost_FourLargeAndThreeMediumWithOneOverweight_SelectsMixedManiaSaving12OverMediumManiaSaving8()
    {
        var order = new Order([
            new Parcel(60, 60, 60, weightKg: 6m), // Large $15
            new Parcel(60, 60, 60, weightKg: 6m), // Large $15
            new Parcel(60, 60, 60, weightKg: 6m), // Large $15
            new Parcel(60, 60, 60, weightKg: 6m), // Large $15
            new Parcel(20, 20, 20, weightKg: 5m), // Medium $12
            new Parcel(20, 20, 20, weightKg: 3m), // Medium $8
            new Parcel(20, 20, 20, weightKg: 3m)  // Medium $8
        ]);

        var quote = _service.CalculateOrderCost(order);

        var discount = Assert.Single(quote.Items, i => i.Cost < 0m);
        Assert.Equal(OrderItemType.MixedParcelManiaDiscount, discount.Type);
        Assert.Equal(-12m, discount.Cost);
        Assert.Equal(76m, quote.TotalCost);
    }

    [Fact]
    public void CalculateOrderCost_FourHeavyAndFourMedium_SplitsMostExpensiveMediumIntoMixedToSave18InsteadOf16()
    {
        var order = new Order([
            new Parcel(100, 50, 50, weightKg: 50m), // Heavy $50
            new Parcel(100, 50, 50, weightKg: 50m), // Heavy $50
            new Parcel(100, 50, 50, weightKg: 50m), // Heavy $50
            new Parcel(100, 50, 50, weightKg: 50m), // Heavy $50
            new Parcel(20, 20, 20, weightKg: 4m),   // Medium $10
            new Parcel(20, 20, 20, weightKg: 3m),   // Medium $8
            new Parcel(20, 20, 20, weightKg: 3m),   // Medium $8
            new Parcel(20, 20, 20, weightKg: 3m)    // Medium $8
        ]);

        var quote = _service.CalculateOrderCost(order);

        var discounts = quote.Items.Where(i => i.Cost < 0m).ToList();
        Assert.Equal(2, discounts.Count);
        Assert.Contains(new OrderItem(OrderItemType.MixedParcelManiaDiscount, -10m), discounts);
        Assert.Contains(new OrderItem(OrderItemType.MediumParcelManiaDiscount, -8m), discounts);
        Assert.Equal(216m, quote.TotalCost);
    }

    [Fact]
    public void CalculateOrderCost_EightLargeAndFiveMedium_FindsGloballyOptimal35DollarSavings()
    {
        // Optimal: Mixed (5 Large -> -$15) + Mixed (3 Large + 2x$12 Medium -> -$12) + Medium ($10,$8,$8 -> -$8) = -$35
        // Naive Medium-first would only save $10 + $15 + $8 = $33.
        var order = new Order([
            new Parcel(60, 60, 60, weightKg: 6m), // Large $15 x8
            new Parcel(60, 60, 60, weightKg: 6m),
            new Parcel(60, 60, 60, weightKg: 6m),
            new Parcel(60, 60, 60, weightKg: 6m),
            new Parcel(60, 60, 60, weightKg: 6m),
            new Parcel(60, 60, 60, weightKg: 6m),
            new Parcel(60, 60, 60, weightKg: 6m),
            new Parcel(60, 60, 60, weightKg: 6m),
            new Parcel(20, 20, 20, weightKg: 5m), // Medium $12
            new Parcel(20, 20, 20, weightKg: 5m), // Medium $12
            new Parcel(20, 20, 20, weightKg: 4m), // Medium $10
            new Parcel(20, 20, 20, weightKg: 3m), // Medium $8
            new Parcel(20, 20, 20, weightKg: 3m)  // Medium $8
        ]);

        var quote = _service.CalculateOrderCost(order);

        var totalSavings = quote.Items.Where(i => i.Cost < 0m).Sum(i => -i.Cost);
        Assert.Equal(35m, totalSavings);
        Assert.Equal(135m, quote.TotalCost); // 8*15 + 12+12+10+8+8 = 170; 170 - 35 = 135
    }

    [Fact]
    public void CalculateOrderCost_FourSmallAndTwoLarge_SelectsMixedManiaSkippingCheapestSmall()
    {
        var order = new Order([
            new Parcel(5, 5, 5, weightKg: 4m),    // Small $9
            new Parcel(5, 5, 5, weightKg: 4m),    // Small $9
            new Parcel(5, 5, 5, weightKg: 4m),    // Small $9
            new Parcel(5, 5, 5, weightKg: 1m),    // Small $3
            new Parcel(60, 60, 60, weightKg: 6m), // Large $15
            new Parcel(60, 60, 60, weightKg: 6m)  // Large $15
        ]);

        var quote = _service.CalculateOrderCost(order);

        var discount = Assert.Single(quote.Items, i => i.Cost < 0m);
        Assert.Equal(OrderItemType.MixedParcelManiaDiscount, discount.Type);
        Assert.Equal(-9m, discount.Cost);
        Assert.Equal(51m, quote.TotalCost);
    }

    [Fact]
    public void CalculateOrderCost_FourLargeThreeMediumOneSmall_CombinesMediumAndMixedManiaFor15Savings()
    {
        var order = new Order([
            new Parcel(60, 60, 60, weightKg: 6m), // Large $15 x4
            new Parcel(60, 60, 60, weightKg: 6m),
            new Parcel(60, 60, 60, weightKg: 6m),
            new Parcel(60, 60, 60, weightKg: 6m),
            new Parcel(20, 20, 20, weightKg: 5m), // Medium $12 x3
            new Parcel(20, 20, 20, weightKg: 5m),
            new Parcel(20, 20, 20, weightKg: 5m),
            new Parcel(5, 5, 5, weightKg: 1m)     // Small $3
        ]);

        var quote = _service.CalculateOrderCost(order);

        var discounts = quote.Items.Where(i => i.Cost < 0m).ToList();
        Assert.Equal(2, discounts.Count);
        Assert.Contains(new OrderItem(OrderItemType.MediumParcelManiaDiscount, -12m), discounts);
        Assert.Contains(new OrderItem(OrderItemType.MixedParcelManiaDiscount, -3m), discounts);
        Assert.Equal(84m, quote.TotalCost);
    }

    [Fact]
    public void CalculateOrderCost_SmallSizedHeavyParcel_DoesNotCountTowardSmallParcelMania()
    {
        var order = new Order([
            new Parcel(5, 5, 5, weightKg: 1m),  // Small $3
            new Parcel(5, 5, 5, weightKg: 1m),  // Small $3
            new Parcel(5, 5, 5, weightKg: 1m),  // Small $3
            new Parcel(5, 5, 5, weightKg: 25m)  // Heavy $50 (cheaper than Small $51)
        ]);

        var quote = _service.CalculateOrderCost(order);

        Assert.DoesNotContain(quote.Items, i => i.Cost < 0m);
        Assert.Equal(59m, quote.TotalCost);
    }

    [Fact]
    public void CalculateOrderCost_DiscountsWithSpeedyShipping_AppliesSpeedyShippingAfterDiscounts()
    {
        // Step 5 example: 3 x $8 + 3 x $10 = $54 subtotal, -$18 discounts = $36, Speedy Shipping = +$36, Total = $72
        var order = new Order(
            [
                new Parcel(20, 20, 20, weightKg: 3m),
                new Parcel(20, 20, 20, weightKg: 3m),
                new Parcel(20, 20, 20, weightKg: 3m),
                new Parcel(20, 20, 20, weightKg: 4m),
                new Parcel(20, 20, 20, weightKg: 4m),
                new Parcel(20, 20, 20, weightKg: 4m)
            ],
            isSpeedyShipping: true);

        var quote = _service.CalculateOrderCost(order);

        Assert.Equal(3, quote.Items.Count(i => i.Type == OrderItemType.MediumParcel && i.Cost == 8m));
        Assert.Equal(3, quote.Items.Count(i => i.Type == OrderItemType.MediumParcel && i.Cost == 10m));
        Assert.Contains(new OrderItem(OrderItemType.MediumParcelManiaDiscount, -8m), quote.Items);
        Assert.Contains(new OrderItem(OrderItemType.MediumParcelManiaDiscount, -10m), quote.Items);
        Assert.Contains(new OrderItem(OrderItemType.SpeedyShipping, 36m), quote.Items);
        Assert.Equal(72m, quote.TotalCost);
    }
}
