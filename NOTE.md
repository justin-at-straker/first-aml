# CourierPricing — Notes, Assumptions & Self-Critique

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

## Self-Critique & What I'd Do Better

1. **`SizeParcelPricingRule` outgrew its name and single responsibility**
   - It began in Step 1 as a pure dimension-threshold rule, then absorbed weight-limit and `Math.Ceiling` overweight logic in Step 3, and was reused in Step 4 for `HeavyParcel` (which has no dimension cap at all). Naming it `ParcelTariffRule` (or splitting eligibility specifications from surcharge calculation) would better reflect its actual role.
2. **Implicit ordering dependency in the modifier pipeline**
   - Correctness depends on `ParcelDiscountModifier` being registered before `SpeedyShippingModifier` in `DefaultPricingRules.CreateOrderModifiers()`. Nothing in the type system stops a caller passing custom modifiers in the wrong order and silently calculating speedy shipping *before* discounts.
3. **Hardcoded promotion structure inside `ParcelDiscountModifier`**
   - The dynamic programming solver is provably optimal for the three specified mania promotions (verified against an exact bitmask brute-force solver in `ParcelDiscountModifierTests`), but `Small`, `Medium`, `Other` and group sizes `4`, `3`, `5` are baked directly into `PoolState`. Adding a fourth bundle promotion (e.g. "every 3rd Large parcel free") would require modifying solver internals rather than registering a new declarative rule. For very large orders (hundreds of parcels), the 3D pool state space would also merit tighter state-pruning or benchmarking.
4. **Primitive obsession & hardcoded rounding policy**
   - Dimensions (cm), weights (kg), and currency ($) all use raw `decimal`, making unit mix-ups possible at call sites. Similarly, `Math.Ceiling` for overweight rounding is hardcoded inside `SizeParcelPricingRule` rather than injected as a configurable rounding policy.
5. **No parcel-to-discount traceability in `OrderQuote`**
   - Each discount `OrderItem` reports its `Type` and negative `Cost`, which satisfies the spec, but doesn't indicate *which* parcels formed each discount group — information a billing or receipt UI consumer would likely want.
6. **Missing `.editorconfig` and `.gitattributes`**
   - Setting these up in the initial scaffold would have prevented mixed LF/CRLF line-ending warnings during git commits and enforced consistent code style across editors and platforms.

---

## Next Steps & Design Patterns for Extensibility

The current implementation uses the **Strategy Pattern** (`IParcelPricingRule`), a **Modifier Pipeline** (`IOrderPricingModifier`), and **Dependency Injection** (`OrderPricingService`). As next steps to evolve this into a production pricing library, I would:

1. **Enforce pricing stages in the type system (Phased Pipeline)**
   - Replace the single untyped `IOrderPricingModifier` list with explicit stages (`ParcelPricing` -> `Discounts` -> `ShippingSurcharges`, via separate interfaces or a `PricingStage` property) so discounts are guaranteed to run before shipping multipliers.
2. **Introduce Value Objects & an `IOverweightRoundingStrategy`**
   - Wrap units and money in strongly typed value objects (`Money`, `Dimensions`, `Weight`) and inject the overweight rounding strategy (ceiling per kg vs exact proportional) to support different regional or contractual billing rules.
3. **Move tariff schedules to data-driven configuration (Specification + Options Pattern)**
   - Extract composable `IParcelSpecification` predicates (e.g. max dimension, volumetric weight, fragile/hazardous flags) and load tier thresholds/prices from an immutable `PricingCatalog` configuration object instead of hardcoded constants in `DefaultPricingRules`.
4. **Decouple discount definitions from the optimizer (`IDiscountOptimizer`)**
   - Express bundle offers declaratively (e.g. `BundleDiscountDefinition(DiscountType, EligibleParcelTypes, GroupSize)`) so promotions can be added or changed via configuration without altering optimization code, and benchmark/optimize solver scalability for large bulk orders.
5. **Add a fluent `OrderPricingServiceBuilder` & `.editorconfig` / `.gitattributes`**
   - Provide a clean builder API alongside the zero-config `new OrderPricingService()` default as configuration options grow, and add `.editorconfig`, `.gitattributes`, and CI test automation.
