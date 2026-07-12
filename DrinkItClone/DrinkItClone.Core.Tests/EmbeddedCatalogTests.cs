using DrinkItClone.Core;
using Xunit;

namespace DrinkItClone.Core.Tests;

public class EmbeddedCatalogTests
{
    [Fact]
    public void Load_RealCatalog_ParsesWithoutErrors()
    {
        var cat = EmbeddedCatalog.Load();
        Assert.True(cat.Products.Count >= 14, $"expected >=14 products, got {cat.Products.Count}");
    }

    [Fact]
    public void Load_LegacySixProducts_KeepTodaysNamesPricesImages()
    {
        var cat = EmbeddedCatalog.Load();
        var byId = cat.Products.ToDictionary(p => p.Id);

        var rasp = byId["raspberry-latte"];
        Assert.Equal("Raspberry Latte with Cheese Foam", rasp.Name);
        Assert.Equal(17.5m, rasp.Sizes[0].Price);
        Assert.Equal(21.0m, rasp.Sizes[1].Price);
        Assert.Equal("drinkit_hero.png", rasp.SceneImage);

        Assert.Equal(14.0m, byId["iced-latte"].Sizes[0].Price);
        Assert.Equal(8.0m, byId["espresso-drinkit"].Sizes[0].Price);
        Assert.Equal(16.0m, byId["cheese-foam-latte"].Sizes[0].Price);
        Assert.Equal(12.5m, byId["seeded-sandwich"].Sizes[0].Price);
        Assert.Equal("food", byId["seeded-sandwich"].Kind);
        Assert.Equal(9.0m, byId["syrniki-jam"].Sizes[0].Price);
    }

    [Fact]
    public void Load_EveryCategoryChip_HasAtLeastOneProduct()
    {
        var cat = EmbeddedCatalog.Load();
        foreach (var c in cat.Categories)
            Assert.True(cat.Products.Any(p => p.Categories.Contains(c)), $"category '{c}' has no products");
    }

    [Fact]
    public void Load_RaspberryLatte_HasProductCardModifiersAndCustomizeGrid()
    {
        var cat = EmbeddedCatalog.Load();
        var rasp = cat.Products.First(p => p.Id == "raspberry-latte");
        Assert.Equal(["raspberry-topping", "cheese-foam", "espresso-drinkit-shot", "healthy-all-in-one"], rasp.ModifierIds);
        Assert.Equal(9, rasp.CustomizeIds.Count);
        Assert.Contains("vanilla", rasp.CustomizeIds);
    }

    [Fact]
    public void Load_StoreAndOrderStatus_MatchCurrentAppContent()
    {
        var cat = EmbeddedCatalog.Load();
        Assert.Equal("West Hollywood", cat.Store.Name);
        Assert.Equal("8424 Santa Monica Blvd, Suite C", cat.Store.Address);
        Assert.Equal("22:00", cat.Store.OpenUntil);
        Assert.Equal("Barista Maria", cat.OrderStatus.Barista);
        Assert.Equal(120, cat.OrderStatus.Points);
    }

    [Fact]
    public void Load_AllDrinks_HaveNutrition()
    {
        var cat = EmbeddedCatalog.Load();
        foreach (var p in cat.Products.Where(p => p.Kind == "drink"))
            Assert.True(p.Nutrition is not null, $"drink '{p.Id}' is missing nutrition");
    }

    [Fact]
    public void Load_Feed_MatchesReferenceSectionOrder()
    {
        var cat = EmbeddedCatalog.Load();
        Assert.Equal(
            ["promos", "loyalty", "productCarousel", "gift", "productCarousel", "compactList", "bigCards"],
            cat.Feed.Select(s => s.Type).ToArray());
        Assert.NotNull(cat.Hero);
        Assert.Equal(2, cat.Promos.Count);
        Assert.NotNull(cat.Loyalty);
        Assert.NotNull(cat.Gift);
    }

    [Fact]
    public void Load_OrderAgainSection_ContainsAnUnavailableProduct()
    {
        var cat = EmbeddedCatalog.Load();
        var orderAgain = cat.Feed.First(s => s.Type == "productCarousel" && s.Title == "order again");
        var byId = cat.Products.ToDictionary(p => p.Id);
        Assert.Contains(orderAgain.ProductIds, id => !byId[id].Available);
    }

    [Fact]
    public void Load_EveryProduct_HasSceneImageOrSceneTint()
    {
        var cat = EmbeddedCatalog.Load();
        foreach (var p in cat.Products)
            Assert.True(p.SceneImage is not null || p.SceneTint is not null,
                $"product '{p.Id}' needs sceneImage or sceneTint for its product page");
    }

    [Fact]
    public void Load_CartConfig_IsCompleteForCheckoutSections()
    {
        var cat = EmbeddedCatalog.Load();
        var cc = cat.CartConfig!;
        Assert.True(cc.Upsell!.ProductIds.Count >= 2);
        Assert.False(string.IsNullOrWhiteSpace(cc.Discount!.Text));
        Assert.False(string.IsNullOrWhiteSpace(cc.PhotoOnReceipt!.Text));
        Assert.False(string.IsNullOrWhiteSpace(cc.Payment!.AddLabel));
    }

    [Fact]
    public void Load_Categories_AreLowercaseReferenceTabs()
    {
        var cat = EmbeddedCatalog.Load();
        Assert.Equal(["coffee", "not coffee", "food", "desserts"], cat.Categories);
    }
}
