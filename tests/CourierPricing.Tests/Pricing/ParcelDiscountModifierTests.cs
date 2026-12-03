using CourierPricing.Models;
using CourierPricing.Pricing;

namespace CourierPricing.Tests.Pricing;

public sealed class ParcelDiscountModifierTests
{
    private readonly ParcelDiscountModifier _modifier = new();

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

    [Fact]
    public void CalculateAdjustments_IgnoresNonParcelItems()
    {
        var order = new Order([new Parcel(5, 5, 5), new Parcel(5, 5, 5)]);
        OrderItem[] items =
        [
            new(OrderItemType.SmallParcel, 3m),
            new(OrderItemType.SmallParcel, 3m),
            new(OrderItemType.SpeedyShipping, 6m),
            new(OrderItemType.SpeedyShipping, 6m),
            new(OrderItemType.SpeedyShipping, 6m)
        ];

        var adjustments = _modifier.CalculateAdjustments(order, items).ToList();

        Assert.Empty(adjustments);
    }

    [Theory]
    [MemberData(nameof(AdversarialCases))]
    public void CalculateAdjustments_MatchesExactBruteForceMaximumSavings(OrderItem[] items)
    {
        var order = new Order([]);

        var adjustments = _modifier.CalculateAdjustments(order, items).ToList();
        var actualSavings = adjustments.Sum(a => -a.Cost);
        var bruteForceMaxSavings = BruteForceMaxSavings(items);

        Assert.Equal(bruteForceMaxSavings, actualSavings);
    }

    public static IEnumerable<object[]> AdversarialCases()
    {
        // Mixed vs Medium with ties and overweight parcels
        yield return
        [
            new OrderItem[]
            {
                new(OrderItemType.LargeParcel, 15m),
                new(OrderItemType.LargeParcel, 15m),
                new(OrderItemType.LargeParcel, 15m),
                new(OrderItemType.LargeParcel, 15m),
                new(OrderItemType.MediumParcel, 12m),
                new(OrderItemType.MediumParcel, 8m),
                new(OrderItemType.MediumParcel, 8m)
            }
        ];

        // 4 Heavy + 4 Medium (non-greedy optimal split)
        yield return
        [
            new OrderItem[]
            {
                new(OrderItemType.HeavyParcel, 50m),
                new(OrderItemType.HeavyParcel, 50m),
                new(OrderItemType.HeavyParcel, 50m),
                new(OrderItemType.HeavyParcel, 50m),
                new(OrderItemType.MediumParcel, 10m),
                new(OrderItemType.MediumParcel, 8m),
                new(OrderItemType.MediumParcel, 8m),
                new(OrderItemType.MediumParcel, 8m)
            }
        ];

        // 4 Small + 3 Medium + 2 Large (all three discount types competing)
        yield return
        [
            new OrderItem[]
            {
                new(OrderItemType.SmallParcel, 11m),
                new(OrderItemType.SmallParcel, 9m),
                new(OrderItemType.SmallParcel, 7m),
                new(OrderItemType.SmallParcel, 3m),
                new(OrderItemType.MediumParcel, 12m),
                new(OrderItemType.MediumParcel, 10m),
                new(OrderItemType.MediumParcel, 8m),
                new(OrderItemType.LargeParcel, 15m),
                new(OrderItemType.LargeParcel, 15m)
            }
        ];

        // Equal-cost tie across Small, Large, and Medium
        yield return
        [
            new OrderItem[]
            {
                new(OrderItemType.SmallParcel, 15m),
                new(OrderItemType.SmallParcel, 15m),
                new(OrderItemType.SmallParcel, 15m),
                new(OrderItemType.SmallParcel, 3m),
                new(OrderItemType.LargeParcel, 15m),
                new(OrderItemType.LargeParcel, 15m),
                new(OrderItemType.MediumParcel, 10m),
                new(OrderItemType.MediumParcel, 10m),
                new(OrderItemType.MediumParcel, 8m)
            }
        ];

        // 5 Heavy + 4 Small + 1 Medium (10 items)
        yield return
        [
            new OrderItem[]
            {
                new(OrderItemType.HeavyParcel, 55m),
                new(OrderItemType.HeavyParcel, 52m),
                new(OrderItemType.HeavyParcel, 50m),
                new(OrderItemType.HeavyParcel, 50m),
                new(OrderItemType.HeavyParcel, 50m),
                new(OrderItemType.SmallParcel, 9m),
                new(OrderItemType.SmallParcel, 7m),
                new(OrderItemType.SmallParcel, 5m),
                new(OrderItemType.SmallParcel, 3m),
                new(OrderItemType.MediumParcel, 12m)
            }
        ];
    }

    private static decimal BruteForceMaxSavings(OrderItem[] items)
    {
        var memo = new Dictionary<int, decimal>();
        var n = items.Length;

        decimal Solve(int mask)
        {
            if (memo.TryGetValue(mask, out var cached))
                return cached;

            var best = 0m;

            // Find first available index to avoid duplicate subset permutations
            var available = new List<int>();
            for (var i = 0; i < n; i++)
            {
                if ((mask & (1 << i)) == 0)
                    available.Add(i);
            }

            if (available.Count < 3)
            {
                memo[mask] = 0m;
                return 0m;
            }

            var first = available[0];

            // Option A: leave 'first' unused
            best = Math.Max(best, Solve(mask | (1 << first)));

            // Option B: 'first' participates in a Medium Mania (3 Medium)
            if (items[first].Type == OrderItemType.MediumParcel)
            {
                var otherMediums = available.Skip(1).Where(i => items[i].Type == OrderItemType.MediumParcel).ToList();
                for (var a = 0; a < otherMediums.Count; a++)
                {
                    for (var b = a + 1; b < otherMediums.Count; b++)
                    {
                        int i1 = otherMediums[a], i2 = otherMediums[b];
                        var saving = Math.Min(items[first].Cost, Math.Min(items[i1].Cost, items[i2].Cost));
                        var nextMask = mask | (1 << first) | (1 << i1) | (1 << i2);
                        best = Math.Max(best, saving + Solve(nextMask));
                    }
                }
            }

            // Option C: 'first' participates in a Small Mania (4 Small)
            if (items[first].Type == OrderItemType.SmallParcel)
            {
                var otherSmalls = available.Skip(1).Where(i => items[i].Type == OrderItemType.SmallParcel).ToList();
                for (var a = 0; a < otherSmalls.Count; a++)
                {
                    for (var b = a + 1; b < otherSmalls.Count; b++)
                    {
                        for (var c = b + 1; c < otherSmalls.Count; c++)
                        {
                            int i1 = otherSmalls[a], i2 = otherSmalls[b], i3 = otherSmalls[c];
                            var saving = Math.Min(
                                Math.Min(items[first].Cost, items[i1].Cost),
                                Math.Min(items[i2].Cost, items[i3].Cost));
                            var nextMask = mask | (1 << first) | (1 << i1) | (1 << i2) | (1 << i3);
                            best = Math.Max(best, saving + Solve(nextMask));
                        }
                    }
                }
            }

            // Option D: 'first' participates in a Mixed Mania (5 of any type)
            var rest = available.Skip(1).ToList();
            for (var a = 0; a < rest.Count; a++)
            {
                for (var b = a + 1; b < rest.Count; b++)
                {
                    for (var c = b + 1; c < rest.Count; c++)
                    {
                        for (var d = c + 1; d < rest.Count; d++)
                        {
                            int i1 = rest[a], i2 = rest[b], i3 = rest[c], i4 = rest[d];
                            var saving = Math.Min(
                                items[first].Cost,
                                Math.Min(
                                    Math.Min(items[i1].Cost, items[i2].Cost),
                                    Math.Min(items[i3].Cost, items[i4].Cost)));
                            var nextMask = mask | (1 << first) | (1 << i1) | (1 << i2) | (1 << i3) | (1 << i4);
                            best = Math.Max(best, saving + Solve(nextMask));
                        }
                    }
                }
            }

            memo[mask] = best;
            return best;
        }

        return Solve(0);
    }
}
