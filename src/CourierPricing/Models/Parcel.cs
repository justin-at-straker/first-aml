namespace CourierPricing.Models;

public sealed record Parcel
{
    public decimal LengthCm { get; }
    public decimal WidthCm { get; }
    public decimal HeightCm { get; }
    public decimal WeightKg { get; }

    public Parcel(decimal lengthCm, decimal widthCm, decimal heightCm, decimal weightKg = 0m)
    {
        if (lengthCm <= 0)
            throw new ArgumentOutOfRangeException(nameof(lengthCm), "Length must be greater than zero.");
        if (widthCm <= 0)
            throw new ArgumentOutOfRangeException(nameof(widthCm), "Width must be greater than zero.");
        if (heightCm <= 0)
            throw new ArgumentOutOfRangeException(nameof(heightCm), "Height must be greater than zero.");
        if (weightKg < 0)
            throw new ArgumentOutOfRangeException(nameof(weightKg), "Weight cannot be negative.");

        LengthCm = lengthCm;
        WidthCm = widthCm;
        HeightCm = heightCm;
        WeightKg = weightKg;
    }

    public decimal MaxDimensionCm => Math.Max(LengthCm, Math.Max(WidthCm, HeightCm));
}
