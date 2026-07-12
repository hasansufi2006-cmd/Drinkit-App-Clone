using System.Text.Json.Serialization;

namespace DrinkItClone.Core;

public sealed class SizeDef
{
    public string Id { get; init; } = "";
    public int? Ml { get; init; }
    public decimal Price { get; init; }
}

public sealed class NutritionDef
{
    public int? CaffeineMg { get; init; }
    public int Kcal { get; init; }
    public double ProteinG { get; init; }
    public double FatsG { get; init; }
    public double CarbsG { get; init; }
}

public sealed class ModifierDef
{
    public string Id { get; init; } = "";
    public string Name { get; init; } = "";
    public decimal Price { get; init; }
    public string? Icon { get; init; }
    /// <summary>Optional card background (hex, e.g. "#A56C6B") for product-page modifier cards.</summary>
    public string? Tint { get; init; }
}

public sealed class ProductDef
{
    public string Id { get; init; } = "";
    public string Name { get; init; } = "";
    public string Kind { get; init; } = "";
    public IReadOnlyList<string> Categories { get; init; } = [];
    public IReadOnlyList<SizeDef> Sizes { get; init; } = [];
    public NutritionDef? Nutrition { get; init; }
    public string? Ingredients { get; init; }
    public string? TileImage { get; init; }
    public string? SceneImage { get; init; }
    /// <summary>Hex page tint used for product-page chrome when there is no SceneImage.</summary>
    public string? SceneTint { get; init; }
    public IReadOnlyList<string> ModifierIds { get; init; } = [];
    public IReadOnlyList<string> CustomizeIds { get; init; } = [];
    public bool Available { get; init; } = true;
    public IReadOnlyList<string> Badges { get; init; } = [];
}

public sealed class StoreDef
{
    public string Name { get; init; } = "";
    public string Address { get; init; } = "";
    public string OpenUntil { get; init; } = "";
    public string Note { get; init; } = "";
    public int PrepMinutes { get; init; }
}

public sealed class OrderStatusDef
{
    public string Barista { get; init; } = "";
    public int Points { get; init; }
}

public sealed class HeroDef
{
    public string Title { get; init; } = "";
    public string LinkText { get; init; } = "";
    public string? Image { get; init; }
}

public sealed class PromoDef
{
    public string Id { get; init; } = "";
    public string Title { get; init; } = "";
    public string Cta { get; init; } = "";
    public string? Image { get; init; }
    /// <summary>Optional card background (hex).</summary>
    public string? Tint { get; init; }
}

public sealed class LoyaltyDef
{
    public string Title { get; init; } = "";
    public int DaysLeft { get; init; }
    public decimal Remaining { get; init; }
    public decimal Target { get; init; }
}

public sealed class GiftDef
{
    public string Title { get; init; } = "";
    public string CardTitle { get; init; } = "";
    public string Subtitle { get; init; } = "";
    public string Cta { get; init; } = "";
    public string? Image { get; init; }
}

public sealed class FeedSectionDef
{
    public string Type { get; init; } = "";
    public string? Title { get; init; }
    public IReadOnlyList<string> ProductIds { get; init; } = [];
}

public sealed class CartUpsellDef
{
    public string Title { get; init; } = "";
    public IReadOnlyList<string> ProductIds { get; init; } = [];
}

public sealed class CartDiscountDef
{
    public string Title { get; init; } = "";
    public string Text { get; init; } = "";
    public string? Tint { get; init; }
}

public sealed class CartPhotoDef
{
    public string Title { get; init; } = "";
    public string Text { get; init; } = "";
    public string Cta { get; init; } = "";
}

public sealed class CartPaymentDef
{
    public string AddLabel { get; init; } = "";
}

public sealed class CartConfigDef
{
    public CartUpsellDef? Upsell { get; init; }
    public CartDiscountDef? Discount { get; init; }
    public CartPhotoDef? PhotoOnReceipt { get; init; }
    public CartPaymentDef? Payment { get; init; }
}

public sealed class CatalogData
{
    public StoreDef Store { get; init; } = new();
    public IReadOnlyList<string> Categories { get; init; } = [];
    public IReadOnlyList<ModifierDef> Modifiers { get; init; } = [];
    public IReadOnlyList<ProductDef> Products { get; init; } = [];
    public OrderStatusDef OrderStatus { get; init; } = new();
    public HeroDef? Hero { get; init; }
    public IReadOnlyList<PromoDef> Promos { get; init; } = [];
    public LoyaltyDef? Loyalty { get; init; }
    public GiftDef? Gift { get; init; }
    public IReadOnlyList<FeedSectionDef> Feed { get; init; } = [];
    [JsonPropertyName("cart")]
    public CartConfigDef? CartConfig { get; init; }
}

public sealed class CatalogFormatException(string message) : Exception(message);
