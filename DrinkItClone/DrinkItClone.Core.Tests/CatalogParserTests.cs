using DrinkItClone.Core;
using Xunit;

namespace DrinkItClone.Core.Tests;

public class CatalogParserTests
{
    private const string MinimalValid = """
    {
      "store": { "name": "Test Store", "address": "1 Main St", "openUntil": "22:00", "note": "Ground floor", "prepMinutes": 5 },
      "categories": ["Coffee"],
      "modifiers": [ { "id": "vanilla", "name": "Vanilla", "price": 2.15, "icon": "ic_vanilla.png" } ],
      "products": [
        {
          "id": "latte", "name": "Latte", "kind": "drink",
          "categories": ["Coffee"],
          "sizes": [ { "id": "M", "ml": 350, "price": 10.0 }, { "id": "L", "ml": 450, "price": 12.0 } ],
          "nutrition": { "caffeineMg": 120, "kcal": 180, "proteinG": 8.2, "fatsG": 9.5, "carbsG": 14.0 },
          "ingredients": "milk, espresso",
          "tileImage": "tile_latte.png",
          "modifierIds": ["vanilla"],
          "customizeIds": ["vanilla"]
        }
      ],
      "orderStatus": { "barista": "Barista Maria", "points": 120 }
    }
    """;

    [Fact]
    public void Parse_MinimalValidCatalog_Succeeds()
    {
        var cat = CatalogParser.Parse(MinimalValid);
        Assert.Equal("Test Store", cat.Store.Name);
        Assert.Single(cat.Products);
        var p = cat.Products[0];
        Assert.Equal("latte", p.Id);
        Assert.Equal(2, p.Sizes.Count);
        Assert.Equal(10.0m, p.Sizes[0].Price);
        Assert.Equal(350, p.Sizes[0].Ml);
        Assert.True(p.Available); // omitted => defaults true
        Assert.Equal(120, p.Nutrition!.CaffeineMg);
        Assert.Empty(p.Badges);   // omitted => empty, not null
    }

    [Fact]
    public void Parse_ExplicitUnavailable_IsFalse()
    {
        var json = MinimalValid.Replace("\"id\": \"latte\",", "\"id\": \"latte\", \"available\": false,");
        var cat = CatalogParser.Parse(json);
        Assert.False(cat.Products[0].Available);
    }

    [Fact]
    public void Parse_MalformedJson_ThrowsCatalogFormatException()
    {
        var ex = Assert.Throws<CatalogFormatException>(() => CatalogParser.Parse("{ not json"));
        Assert.Contains("JSON", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Parse_DuplicateProductIds_Throws()
    {
        var catJson = System.Text.Json.Nodes.JsonNode.Parse(MinimalValid)!;
        var products = catJson["products"]!.AsArray();
        products.Add(System.Text.Json.Nodes.JsonNode.Parse(products[0]!.ToJsonString()));
        var ex = Assert.Throws<CatalogFormatException>(() => CatalogParser.Parse(catJson.ToJsonString()));
        Assert.Contains("latte", ex.Message);
        Assert.Contains("duplicate", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Parse_UnknownModifierReference_Throws()
    {
        var json = MinimalValid.Replace("\"modifierIds\": [\"vanilla\"]", "\"modifierIds\": [\"nope\"]");
        var ex = Assert.Throws<CatalogFormatException>(() => CatalogParser.Parse(json));
        Assert.Contains("nope", ex.Message);
    }

    [Fact]
    public void Parse_UnknownCategoryOnProduct_Throws()
    {
        // raw string literal strips 4 leading spaces: product categories line keeps 6, top-level keeps 2
        var json = MinimalValid.Replace("      \"categories\": [\"Coffee\"],", "      \"categories\": [\"Tea\"],");
        Assert.NotEqual(MinimalValid, json); // guard: replacement must have matched
        var ex = Assert.Throws<CatalogFormatException>(() => CatalogParser.Parse(json));
        Assert.Contains("Tea", ex.Message);
    }

    [Fact]
    public void Parse_DrinkSizeWithoutMl_Throws()
    {
        var json = MinimalValid.Replace("{ \"id\": \"M\", \"ml\": 350, \"price\": 10.0 }", "{ \"id\": \"M\", \"price\": 10.0 }");
        var ex = Assert.Throws<CatalogFormatException>(() => CatalogParser.Parse(json));
        Assert.Contains("ml", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Parse_ProductWithoutSizes_Throws()
    {
        var json = MinimalValid.Replace("\"sizes\": [ { \"id\": \"M\", \"ml\": 350, \"price\": 10.0 }, { \"id\": \"L\", \"ml\": 450, \"price\": 12.0 } ],", "\"sizes\": [],");
        var ex = Assert.Throws<CatalogFormatException>(() => CatalogParser.Parse(json));
        Assert.Contains("size", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Parse_InvalidKind_Throws()
    {
        var json = MinimalValid.Replace("\"kind\": \"drink\"", "\"kind\": \"snack\"");
        var ex = Assert.Throws<CatalogFormatException>(() => CatalogParser.Parse(json));
        Assert.Contains("snack", ex.Message);
    }

    private static System.Text.Json.Nodes.JsonNode WithFeed(string feedJson, string? extraTopLevel = null)
    {
        var node = System.Text.Json.Nodes.JsonNode.Parse(MinimalValid)!;
        node["feed"] = System.Text.Json.Nodes.JsonNode.Parse(feedJson);
        if (extraTopLevel is not null)
        {
            var extra = System.Text.Json.Nodes.JsonNode.Parse(extraTopLevel)!.AsObject();
            foreach (var (k, v) in extra.ToList()) { extra.Remove(k); node[k] = v; }
        }
        return node;
    }

    [Fact]
    public void Parse_FeedWithUnknownSectionType_Throws()
    {
        var node = WithFeed("""[ { "type": "carousel3d" } ]""");
        var ex = Assert.Throws<CatalogFormatException>(() => CatalogParser.Parse(node.ToJsonString()));
        Assert.Contains("carousel3d", ex.Message);
    }

    [Fact]
    public void Parse_FeedProductSectionWithUnknownProduct_Throws()
    {
        var node = WithFeed("""[ { "type": "productCarousel", "title": "t", "productIds": ["ghost"] } ]""");
        var ex = Assert.Throws<CatalogFormatException>(() => CatalogParser.Parse(node.ToJsonString()));
        Assert.Contains("ghost", ex.Message);
    }

    [Fact]
    public void Parse_FeedProductSectionWithNoProducts_Throws()
    {
        var node = WithFeed("""[ { "type": "bigCards", "title": "t" } ]""");
        var ex = Assert.Throws<CatalogFormatException>(() => CatalogParser.Parse(node.ToJsonString()));
        Assert.Contains("bigCards", ex.Message);
    }

    [Fact]
    public void Parse_FeedPromosSectionWithoutPromos_Throws()
    {
        var node = WithFeed("""[ { "type": "promos" } ]""");
        var ex = Assert.Throws<CatalogFormatException>(() => CatalogParser.Parse(node.ToJsonString()));
        Assert.Contains("promos", ex.Message);
    }

    [Fact]
    public void Parse_FeedLoyaltySectionWithoutLoyalty_Throws()
    {
        var node = WithFeed("""[ { "type": "loyalty" } ]""");
        var ex = Assert.Throws<CatalogFormatException>(() => CatalogParser.Parse(node.ToJsonString()));
        Assert.Contains("loyalty", ex.Message);
    }

    [Fact]
    public void Parse_FeedGiftSectionWithoutGift_Throws()
    {
        var node = WithFeed("""[ { "type": "gift" } ]""");
        var ex = Assert.Throws<CatalogFormatException>(() => CatalogParser.Parse(node.ToJsonString()));
        Assert.Contains("gift", ex.Message);
    }

    [Fact]
    public void Parse_CartUpsellWithUnknownProduct_Throws()
    {
        var node = System.Text.Json.Nodes.JsonNode.Parse(MinimalValid)!;
        node["cart"] = System.Text.Json.Nodes.JsonNode.Parse(
            """{ "upsell": { "title": "tastier together", "productIds": ["ghost"] } }""");
        var ex = Assert.Throws<CatalogFormatException>(() => CatalogParser.Parse(node.ToJsonString()));
        Assert.Contains("ghost", ex.Message);
    }

    [Fact]
    public void Parse_ValidCartConfig_Succeeds()
    {
        var node = System.Text.Json.Nodes.JsonNode.Parse(MinimalValid)!;
        node["cart"] = System.Text.Json.Nodes.JsonNode.Parse(
            """
            {
              "upsell": { "title": "tastier together", "productIds": ["latte"] },
              "discount": { "title": "discounts and promotions", "text": "-50% on three croissants", "tint": "#E7EFDC" },
              "photoOnReceipt": { "title": "photo on receipt", "text": "Take a pic", "cta": "Add photo" },
              "payment": { "addLabel": "Add card" }
            }
            """);
        var cat = CatalogParser.Parse(node.ToJsonString());
        Assert.Equal("tastier together", cat.CartConfig!.Upsell!.Title);
        Assert.Equal("Add card", cat.CartConfig.Payment!.AddLabel);
        Assert.Contains("croissants", cat.CartConfig.Discount!.Text);
        Assert.Equal("Add photo", cat.CartConfig.PhotoOnReceipt!.Cta);
    }

    [Fact]
    public void Parse_ValidFeed_Succeeds()
    {
        var node = WithFeed(
            """
            [
              { "type": "promos" },
              { "type": "loyalty" },
              { "type": "gift" },
              { "type": "productCarousel", "title": "usual?", "productIds": ["latte"] }
            ]
            """,
            """
            {
              "hero": { "title": "Warm", "linkText": "More", "image": null },
              "promos": [ { "id": "p1", "title": "Promo", "cta": "Apply", "image": null } ],
              "loyalty": { "title": "kitbox", "daysLeft": 29, "remaining": 23.96, "target": 50 },
              "gift": { "title": "pay it forward", "cardTitle": "Gift for a friend", "subtitle": "s", "cta": "Give a gift", "image": null }
            }
            """);
        var cat = CatalogParser.Parse(node.ToJsonString());
        Assert.Equal(4, cat.Feed.Count);
        Assert.Equal("Warm", cat.Hero!.Title);
        Assert.Single(cat.Promos);
        Assert.Equal(29, cat.Loyalty!.DaysLeft);
        Assert.Equal("Give a gift", cat.Gift!.Cta);
    }
}
