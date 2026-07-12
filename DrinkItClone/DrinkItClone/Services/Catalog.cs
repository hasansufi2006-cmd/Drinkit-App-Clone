using DrinkItClone.Core;

namespace DrinkItClone.Services;

/// <summary>
/// App-side view over the JSON catalog (DrinkItClone.Core/Data/catalog.json).
/// Loads once at first touch; a malformed catalog fails fast with CatalogFormatException.
/// </summary>
public static class Catalog
{
    public static CatalogData Data { get; } = EmbeddedCatalog.Load();

    public static IReadOnlyList<ProductDef> Products => Data.Products;
    public static IReadOnlyList<string> Categories => Data.Categories;

    public static ProductDef Selected { get; set; } = Data.Products[0];

    public static ModifierDef Modifier(string id) => Data.Modifiers.First(m => m.Id == id);

    // The M/L pill is fixed UI until Phase 3; map M→first size, L→second (or last available).
    public static SizeDef SizeOf(ProductDef p, string sizeLabel) =>
        sizeLabel == "L" && p.Sizes.Count > 1 ? p.Sizes[1] : p.Sizes[0];

    public static decimal PriceOf(ProductDef p, string sizeLabel) => SizeOf(p, sizeLabel).Price;

    public static bool HasHeroScene(ProductDef p) => p.SceneImage is not null;

    public static string? DisplayImage(ProductDef p) => p.SceneImage ?? p.TileImage;
}
