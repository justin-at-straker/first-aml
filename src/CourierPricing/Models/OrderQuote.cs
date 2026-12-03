namespace CourierPricing.Models;

public sealed record OrderQuote
{
    public IReadOnlyList<OrderItem> Items { get; }
    public decimal TotalCost { get; }

    public OrderQuote(IEnumerable<OrderItem> items)
    {
        ArgumentNullException.ThrowIfNull(items);

        var itemList = items.ToList();
        if (itemList.Any(item => item is null))
            throw new ArgumentException("Quote cannot contain null items.", nameof(items));

        Items = itemList.AsReadOnly();
        TotalCost = Items.Sum(item => item.Cost);
    }
}
