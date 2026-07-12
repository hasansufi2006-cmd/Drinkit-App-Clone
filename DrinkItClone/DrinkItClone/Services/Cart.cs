namespace DrinkItClone.Services;

public sealed class CartItem
{
    public required string Name { get; init; }
    public required string Size { get; set; }
    public required decimal Price { get; set; }
    public required string Image { get; init; }
    public int Quantity { get; set; } = 1;
}

/// <summary>In-memory cart state shared across pages.</summary>
public static class Cart
{
    public static List<CartItem> Items { get; } = new();

    public static event Action? Changed;

    public static decimal Total => Items.Sum(i => i.Price * i.Quantity);
    public static int Count => Items.Sum(i => i.Quantity);

    public static void Add(string name, string size, decimal price, string image)
    {
        var existing = Items.FirstOrDefault(i => i.Name == name && i.Size == size);
        if (existing is not null) existing.Quantity++;
        else Items.Add(new CartItem { Name = name, Size = size, Price = price, Image = image });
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
