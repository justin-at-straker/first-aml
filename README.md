# CourierPricing

A pure C# / .NET 10 class library for calculating the delivery cost of an order of parcels, selecting the cheapest option for each parcel and the highest-saving combination of order discounts.

No CLI, HTTP, or UI layer is included — the library is consumed directly via its xUnit test suite.

## Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download) (solution uses `net10.0` and `.slnx`)

## Running Tests

```bash
dotnet test CourierPricing.slnx
```

All **119 xUnit tests** pass with `0` warnings and `0` errors.

## Implemented Steps

1. **Step 1 — Size-based parcel pricing**: Small (`< 10 cm`, `$3`), Medium (`< 50 cm`, `$8`), Large (`< 100 cm`, `$15`), XL (`>= 100 cm`, `$25`).
2. **Step 2 — Speedy shipping**: Optional order-level modifier that doubles total order cost as a separate `SpeedyShipping` line item without altering individual parcel prices.
3. **Step 3 — Weight limits & overweight surcharges**: `+$2/kg` over `1 kg` (Small), `3 kg` (Medium), `6 kg` (Large), and `10 kg` (XL), rounding partial kg up (`Math.Ceiling`).
4. **Step 4 — Heavy parcel tier**: `$50` up to `50 kg` + `+$1/kg` over `50 kg` (any dimensions), automatically selected whenever cheaper than a parcel's size tier + overweight fee.
5. **Step 5 — Optimal parcel mania discounts**: Small (every 4th free), Medium (every 3rd free), and Mixed (every 5th free), each parcel used at most once, cheapest parcel free per group, globally optimized via dynamic programming to maximize total savings, with speedy shipping applied after discounts.

## Usage Example

```csharp
using CourierPricing.Models;
using CourierPricing.Services;

var service = new OrderPricingService();

var order = new Order(
    parcels:
    [
        new Parcel(lengthCm: 5m, widthCm: 5m, heightCm: 5m, weightKg: 1m),
        new Parcel(lengthCm: 20m, widthCm: 20m, heightCm: 20m, weightKg: 4m),
        new Parcel(lengthCm: 100m, widthCm: 50m, heightCm: 50m, weightKg: 55m)
    ],
    isSpeedyShipping: true);

OrderQuote quote = service.CalculateOrderCost(order);

// quote.Items -> individual parcel items, any discount items (negative cost), and SpeedyShipping
// quote.TotalCost -> sum of all item costs
```

## Project Structure

```text
CourierPricing.slnx
├── src/CourierPricing/
│   ├── Interfaces/   # IOrderPricingService, IParcelPricingRule, IOrderPricingModifier
│   ├── Models/       # Parcel, Order, OrderItem, OrderItemType, OrderQuote
│   ├── Pricing/      # SizeParcelPricingRule, ParcelDiscountModifier, SpeedyShippingModifier, DefaultPricingRules
│   └── Services/     # OrderPricingService
├── tests/CourierPricing.Tests/
│   ├── Pricing/      # Rule and modifier unit tests (including brute-force discount optimality checks)
│   └── Services/     # End-to-end behavioral order pricing tests
├── NOTE.md           # Assumptions, self-critique, design patterns, and next steps
└── TRANSCRIPT.md     # Exported Antigravity (AGY) agentic AI session transcript
```

## Documentation

- [NOTE.md](NOTE.md) — Assumptions made along the way, honest self-critique / what I'd do better, and next steps for extensibility.
- [TRANSCRIPT.md](TRANSCRIPT.md) — Full sanitized session transcript from the Antigravity (AGY) CLI session used during development.
