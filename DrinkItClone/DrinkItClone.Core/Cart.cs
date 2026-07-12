namespace DrinkItClone.Core;

public sealed class CartItem
{
    public required string Name { get; init; }
    public required string Size { get; set; }
    public required decimal Price { get; set; }
    public required string Image { get; init; }
    public IReadOnlyList<string> Modifiers { get; init; } = [];
    public int Quantity { get; set; } = 1;
}

/// <summary>In-memory cart state shared across pages.</summary>
public static class Cart
{
    public static List<CartItem> Items { get; } = new();

    public static event Action? Changed;

    public static decimal Total => Items.Sum(i => i.Price * i.Quantity);
    public static int Count => Items.Sum(i => i.Quantity);

    public static void Add(string name, string size, decimal price, string image,
                           IReadOnlyList<string>? modifiers = null)
    {
        var mods = modifiers ?? [];
        var existing = Items.FirstOrDefault(i =>
            i.Name == name && i.Size == size && i.Modifiers.SequenceEqual(mods));
        if (existing is not null) existing.Quantity++;
        else Items.Add(new CartItem { Name = name, Size = size, Price = price, Image = image, Modifiers = mods });
        Changed?.Invoke();
    }

    public static void SetQuantity(CartItem item, int quantity)
    {
        if (quantity <= 0) Items.Remove(item);
        else item.Quantity = quantity;
        Changed?.Invoke();
    }

    public static void Clear()
    {
        Items.Clear();
        Changed?.Invoke();
    }
}
