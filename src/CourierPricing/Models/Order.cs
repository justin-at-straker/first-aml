namespace CourierPricing.Models;

public sealed record Order
{
    public IReadOnlyList<Parcel> Parcels { get; }

    public Order(IEnumerable<Parcel> parcels)
    {
        ArgumentNullException.ThrowIfNull(parcels);

        var parcelList = parcels.ToList();
        if (parcelList.Any(parcel => parcel is null))
            throw new ArgumentException("Order cannot contain null parcels.", nameof(parcels));

        Parcels = parcelList.AsReadOnly();
    }
}
