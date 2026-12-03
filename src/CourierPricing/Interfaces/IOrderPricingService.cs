using CourierPricing.Models;

namespace CourierPricing.Interfaces;

public interface IOrderPricingService
{
    OrderQuote CalculateOrderCost(Order order);
}
