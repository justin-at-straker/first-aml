using CourierPricing.Interfaces;
using CourierPricing.Models;
using CourierPricing.Pricing;

namespace CourierPricing.Services;

public sealed class OrderPricingService : IOrderPricingService
{
    private readonly IReadOnlyList<IParcelPricingRule> _parcelPricingRules;

    public OrderPricingService()
        : this(DefaultPricingRules.Create())
    {
    }

    public OrderPricingService(IEnumerable<IParcelPricingRule> parcelPricingRules)
    {
        ArgumentNullException.ThrowIfNull(parcelPricingRules);

        var rules = parcelPricingRules.ToList();
        if (rules.Count == 0)
            throw new ArgumentException("At least one parcel pricing rule must be provided.", nameof(parcelPricingRules));
        if (rules.Any(rule => rule is null))
            throw new ArgumentException("Pricing rules cannot contain null entries.", nameof(parcelPricingRules));

        _parcelPricingRules = rules.AsReadOnly();
    }

    public OrderQuote CalculateOrderCost(Order order)
    {
        ArgumentNullException.ThrowIfNull(order);

        var items = new List<OrderItem>(order.Parcels.Count);
        foreach (var parcel in order.Parcels)
        {
            items.Add(CalculateCheapestParcelItem(parcel));
        }

        return new OrderQuote(items);
    }

    private OrderItem CalculateCheapestParcelItem(Parcel parcel)
    {
        OrderItem? cheapest = null;

        foreach (var rule in _parcelPricingRules)
        {
            var candidate = rule.TryCalculate(parcel);
            if (candidate is not null && (cheapest is null || candidate.Cost < cheapest.Cost))
            {
                cheapest = candidate;
            }
        }

        return cheapest ?? throw new InvalidOperationException("No pricing rule applies to the given parcel.");
    }
}
