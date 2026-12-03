using CourierPricing.Interfaces;
using CourierPricing.Models;

namespace CourierPricing.Pricing;

public sealed class ParcelDiscountModifier : IOrderPricingModifier
{
    private const int SmallManiaGroupSize = 4;
    private const int MediumManiaGroupSize = 3;
    private const int MixedManiaGroupSize = 5;

    private enum ParcelBucket
    {
        Small,
        Medium,
        Other
    }

    private readonly record struct PricedParcel(ParcelBucket Bucket, decimal Cost);
    private readonly record struct PoolState(int Small, int Medium, int Other);
    private readonly record struct Transition(decimal TotalSavings, PoolState PreviousState, OrderItem? Discount);

    public IEnumerable<OrderItem> CalculateAdjustments(Order order, IReadOnlyList<OrderItem> currentItems)
    {
        ArgumentNullException.ThrowIfNull(order);
        ArgumentNullException.ThrowIfNull(currentItems);

        var parcels = ExtractPricedParcels(currentItems);
        if (parcels.Count < MediumManiaGroupSize)
            return [];

        parcels.Sort((a, b) =>
        {
            var costComparison = b.Cost.CompareTo(a.Cost);
            return costComparison != 0 ? costComparison : a.Bucket.CompareTo(b.Bucket);
        });

        var layers = BuildOptimalLayers(parcels);
        return ReconstructDiscounts(layers);
    }

    private static List<PricedParcel> ExtractPricedParcels(IReadOnlyList<OrderItem> currentItems)
    {
        var parcels = new List<PricedParcel>(currentItems.Count);
        foreach (var item in currentItems)
        {
            if (item.Cost <= 0m)
                continue;

            var bucket = TryClassifyParcel(item.Type);
            if (bucket is not null)
            {
                parcels.Add(new PricedParcel(bucket.Value, item.Cost));
            }
        }

        return parcels;
    }

    private static ParcelBucket? TryClassifyParcel(OrderItemType itemType) => itemType switch
    {
        OrderItemType.SmallParcel => ParcelBucket.Small,
        OrderItemType.MediumParcel => ParcelBucket.Medium,
        OrderItemType.LargeParcel or OrderItemType.XLParcel or OrderItemType.HeavyParcel => ParcelBucket.Other,
        _ => null
    };

    private static Dictionary<PoolState, Transition>[] BuildOptimalLayers(List<PricedParcel> parcels)
    {
        var count = parcels.Count;
        var layers = new Dictionary<PoolState, Transition>[count + 1];
        layers[0] = new Dictionary<PoolState, Transition>
        {
            [new PoolState(0, 0, 0)] = new Transition(0m, default, null)
        };

        for (var i = 0; i < count; i++)
        {
            var parcel = parcels[i];
            var remainingAfter = count - 1 - i;
            var maxUsefulPerBucket = (MixedManiaGroupSize - 1) * remainingAfter;
            var nextLayer = new Dictionary<PoolState, Transition>();

            void Record(PoolState candidate, decimal totalSavings, PoolState previousState, OrderItem? discount)
            {
                var normalized = new PoolState(
                    Math.Min(candidate.Small, maxUsefulPerBucket),
                    Math.Min(candidate.Medium, maxUsefulPerBucket),
                    Math.Min(candidate.Other, maxUsefulPerBucket));

                if (!nextLayer.TryGetValue(normalized, out var existing) || totalSavings > existing.TotalSavings)
                {
                    nextLayer[normalized] = new Transition(totalSavings, previousState, discount);
                }
            }

            foreach (var (state, transition) in layers[i])
            {
                if (parcel.Bucket == ParcelBucket.Small && state.Small >= SmallManiaGroupSize - 1)
                {
                    var nextState = state with { Small = state.Small - (SmallManiaGroupSize - 1) };
                    Record(
                        nextState,
                        transition.TotalSavings + parcel.Cost,
                        state,
                        new OrderItem(OrderItemType.SmallParcelManiaDiscount, -parcel.Cost));
                }

                if (parcel.Bucket == ParcelBucket.Medium && state.Medium >= MediumManiaGroupSize - 1)
                {
                    var nextState = state with { Medium = state.Medium - (MediumManiaGroupSize - 1) };
                    Record(
                        nextState,
                        transition.TotalSavings + parcel.Cost,
                        state,
                        new OrderItem(OrderItemType.MediumParcelManiaDiscount, -parcel.Cost));
                }

                if (state.Small + state.Medium + state.Other >= MixedManiaGroupSize - 1)
                {
                    var requiredFromPool = MixedManiaGroupSize - 1;
                    var useOther = Math.Min(state.Other, requiredFromPool);
                    var remainingNeeded = requiredFromPool - useOther;
                    var minUseSmall = Math.Max(0, remainingNeeded - state.Medium);
                    var maxUseSmall = Math.Min(remainingNeeded, state.Small);

                    for (var useSmall = minUseSmall; useSmall <= maxUseSmall; useSmall++)
                    {
                        var useMedium = remainingNeeded - useSmall;
                        var nextState = new PoolState(
                            state.Small - useSmall,
                            state.Medium - useMedium,
                            state.Other - useOther);

                        Record(
                            nextState,
                            transition.TotalSavings + parcel.Cost,
                            state,
                            new OrderItem(OrderItemType.MixedParcelManiaDiscount, -parcel.Cost));
                    }
                }

                // Keeping a 5th 'Other' parcel can never beat closing a Mixed Mania group immediately.
                if (parcel.Bucket == ParcelBucket.Other && state.Other == MixedManiaGroupSize - 1)
                    continue;

                var keptState = parcel.Bucket switch
                {
                    ParcelBucket.Small => state with { Small = state.Small + 1 },
                    ParcelBucket.Medium => state with { Medium = state.Medium + 1 },
                    _ => state with { Other = state.Other + 1 }
                };

                Record(keptState, transition.TotalSavings, state, null);
            }

            layers[i + 1] = nextLayer;
        }

        return layers;
    }

    private static List<OrderItem> ReconstructDiscounts(Dictionary<PoolState, Transition>[] layers)
    {
        var finalLayer = layers[^1];
        var currentState = finalLayer.MaxBy(entry => entry.Value.TotalSavings).Key;
        var discounts = new List<OrderItem>();

        for (var i = layers.Length - 1; i > 0; i--)
        {
            var step = layers[i][currentState];
            if (step.Discount is not null)
            {
                discounts.Add(step.Discount);
            }

            currentState = step.PreviousState;
        }

        return discounts;
    }
}
