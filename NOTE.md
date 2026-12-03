# CourierPricing — Notes, Assumptions & Design Considerations

## Assumptions Made

### 1. Units, Currency & Input Validation
- **Units & currency**: Parcel dimensions are represented in centimetres (`decimal`), weight in kilograms (`decimal`), and prices in a single implicit currency (`decimal` dollars). Multi-currency conversion and tax are out of scope (`src/CourierPricing/Models/Parcel.cs`).
- **Positive dimensions & optional weight**: All three dimensions (`LengthCm`, `WidthCm`, `HeightCm`) must be strictly `> 0`. `WeightKg` defaults to `0m` so callers who omit weight are not charged overweight fees; negative weights throw `ArgumentOutOfRangeException`.
- **Orientation-independent sizing**: Size thresholds (`< 10 cm`, `< 50 cm`, `< 100 cm`, `>= 100 cm`) are evaluated against `MaxDimensionCm`, so length/width/height may be supplied in any order.

### 2. Overweight Charges & Parcel Tier Selection
- **Fractional overweight rounds up**: Weight exceeding a parcel's limit is charged per whole kg or part thereof using `Math.Ceiling(weightKg - weightLimitKg)` (e.g. `1.5 kg` on a `1 kg` limit incurs `+$2`) (`src/CourierPricing/Pricing/SizeParcelPricingRule.cs`).
- **Overweight charges are included in parcel cost**: Unlike Speedy Shipping and Discounts, overweight surcharges are folded directly into each parcel's individual `OrderItem.Cost` rather than listed as a separate line item.
- **Smaller parcels qualify for larger/heavy tiers**: A parcel physically fits into any tier whose max dimension exceeds `MaxDimensionCm` (or is unbounded, as with `XLParcel` and `HeavyParcel`). Evaluating all applicable rules guarantees the cheapest option is always selected (e.g. a small-sized `25 kg` parcel is priced as `HeavyParcel` at `$50` rather than `SmallParcel` at `$51`).
- **Parcel cost tie-breaking**: When two rules produce the exact same lowest cost (e.g. a `24 kg` Medium parcel costs `$50` under both `MediumParcel` and `HeavyParcel`), the first matching rule in `DefaultPricingRules` is selected (`MediumParcel`).

### 3. Speedy Shipping & Empty Orders
- **Empty orders**: An order with `0` parcels returns an empty `Items` collection and `TotalCost = 0m`, even when `IsSpeedyShipping` is `true` — no `$0` `SpeedyShipping` item is emitted when nothing is shipped (`src/CourierPricing/Pricing/SpeedyShippingModifier.cs`).
- **Positive post-discount subtotal**: `SpeedyShipping` is added as a separate line item equal to the net post-discount subtotal (doubling total cost while leaving individual parcel prices unchanged) only when that subtotal is `> 0m`.

### 4. Discounts
- **Discounts use the selected cheapest parcel type**: A small-dimension `25 kg` parcel priced as `HeavyParcel` (`$50`) counts toward Mixed Parcel Mania, not Small Parcel Mania (`src/CourierPricing/Pricing/ParcelDiscountModifier.cs`).
- **Two-stage optimization (parcel tier first, discounts second)**: Each parcel is first assigned its cheapest individual tier, and discounts are then globally optimized across those priced parcels. The library does not intentionally pick a more expensive individual parcel tier to unlock a larger bundle discount, honoring both *"In all circumstances the cheapest option for sending each parcel should be selected"* and *"Discounts should not impact the price of individual parcels"*.
- **Separate line item per applied discount**: Each triggered discount is emitted as its own negative-cost `OrderItem` (`SmallParcelManiaDiscount`, `MediumParcelManiaDiscount`, `MixedParcelManiaDiscount`) rather than aggregated into a single combined discount item.
- **Discount tie-breaking**: When multiple discount combinations achieve the exact same maximum savings (e.g. Medium Mania vs Mixed Mania both saving `$8`), the solver deterministically retains the first optimal transition (preferring specific Small/Medium mania over Mixed mania).

---

## Design Patterns Used & Suggested Improvements

### Currently Used
- **Strategy Pattern** (`IParcelPricingRule` / `SizeParcelPricingRule`): Encapsulates parcel pricing tiers so adding `HeavyParcel` required no changes to `OrderPricingService`.
- **Modifier Pipeline** (`IOrderPricingModifier` -> `ParcelDiscountModifier` -> `SpeedyShippingModifier`): Separates per-parcel pricing from order-level adjustments while keeping individual parcel items immutable.
- **Dependency Injection**: `OrderPricingService` accepts `IEnumerable<IParcelPricingRule>` and `IEnumerable<IOrderPricingModifier>`, enabling custom rule sets and isolated unit testing.

### Suggested Patterns for Future Extensibility & Maintainability
1. **Phased Pipeline / Explicit Pricing Stages**
   - *Why*: Currently `ParcelDiscountModifier` must be registered before `SpeedyShippingModifier` in `DefaultPricingRules.CreateOrderModifiers()`. Passing modifiers in the wrong order would silently apply speedy shipping before discounts.
   - *Approach*: Split modifiers by explicit phase (`ParcelPricing` -> `Discounts` -> `ShippingSurcharges`, via distinct interfaces or a `PricingStage` property) so ordering invariants are enforced by construction.
2. **Value Objects (`Money`, `Dimensions`, `Weight`) + Rounding Strategy (`IOverweightRoundingStrategy`)**
   - *Why*: Using raw `decimal` for cm, kg, and dollars makes unit mix-ups possible and hardcodes `Math.Ceiling` inside `SizeParcelPricingRule`.
   - *Approach*: Introduce strongly typed value objects for units/currency and extract an injectable `IOverweightRoundingStrategy` (e.g. ceiling per kg vs exact proportional) to support different billing contracts or regions.
3. **Specification Pattern (`IParcelSpecification`) + Options/Catalog Configuration**
   - *Why*: Dimension/weight thresholds and prices are currently hardcoded in `DefaultPricingRules`, and `SizeParcelPricingRule` combines eligibility and weight-surcharge logic.
   - *Approach*: Compose eligibility predicates with specifications (e.g. `MaxDimensionSpec`, `VolumetricWeightSpec`, `FragileSpec`) and load rates from an immutable configuration/options model (`PricingCatalog`) so tariff updates don't require code changes.
4. **Declarative Discount Definitions + Strategy for Optimization (`IDiscountOptimizer`)**
   - *Why*: `ParcelDiscountModifier` currently hardcodes the three bundle sizes (`4`, `3`, `5`) and three buckets (`Small`, `Medium`, `Other`) inside its dynamic programming state.
   - *Approach*: Model promotions as data (e.g. `BundleDiscountDefinition(DiscountType, EligibleParcelTypes, GroupSize)`) evaluated by an `IDiscountOptimizer` strategy so new promotions (e.g. Large parcel mania, percentage coupons, seasonal promos) can be added without modifying solver internals.
5. **Builder Pattern (`OrderPricingServiceBuilder`)**
   - *Why*: As parcel rules, rounding policies, discount definitions, and modifiers grow, constructor overloads on `OrderPricingService` will become harder to use and maintain.
   - *Approach*: Expose a fluent builder (e.g. `OrderPricingService.CreateBuilder().WithDefaultTiers().WithOverweightRounding(...).WithDiscounts(...).Build()`) alongside the zero-config `new OrderPricingService()` default.
