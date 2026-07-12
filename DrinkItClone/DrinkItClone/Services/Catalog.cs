namespace DrinkItClone.Services;

public sealed record Product(string Name, decimal Price, string Image, string Category, bool HasHeroScene = false);

/// <summary>Product catalog + current selection passed between Menu and Product pages.</summary>
public static class Catalog
{
    public static readonly Product[] Products =
    [
        new("Raspberry Latte", 17.5m, "drinkit_hero.png", "Coffee", HasHeroScene: true),
        new("Iced Latte", 14.0m, "drinkit_food_latte.png", "Coffee"),
        new("Espresso Drinkit", 8.0m, "drinkit_ic_espresso.png", "Coffee"),
        new("Cheese Foam Latte", 16.0m, "drinkit_ic_cheesefoam.png", "Coffee"),
        new("Seeded Sandwich", 12.5m, "drinkit_food_sandwich.png", "Food"),
        new("Syrniki with Jam", 9.0m, "drinkit_food_syrniki.png", "Desserts"),
    ];

    public static readonly string[] Categories = ["Coffee", "Not coffee", "Food", "Desserts"];

    public static Product Selected { get; set; } = Products[0];
}
