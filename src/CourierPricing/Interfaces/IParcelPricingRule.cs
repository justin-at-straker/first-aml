using CourierPricing.Models;

namespace CourierPricing.Interfaces;

public interface IParcelPricingRule
{
    OrderItem? TryCalculate(Parcel parcel);
}
