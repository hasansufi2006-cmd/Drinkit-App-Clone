# Phase 2 — Home Feed Rebuild Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Replace the grid home screen with Drinkit's real information architecture — full-bleed campaign hero with store header, text category tabs, and a personalized sectioned feed (promos / loyalty / "want your usual?" / gift / order-again with out-of-stock / worth-a-shot / new-for-you) — all driven by `catalog.json`.

**Architecture:** Extend `DrinkItClone.Core` with feed models (`HeroDef`, `PromoDef`, `LoyaltyDef`, `GiftDef`, `FeedSectionDef`) and validation; author the feed content in `catalog.json`; rewrite `MenuPage.xaml` as one scrolling surface (hero → tabs → feed-or-grid) with the cart pill floating on top; section renderers live in a new partial `MenuPage.Feed.cs` (a builder method per section type — consistent with this codebase's code-built-UI pattern; the spec's DataTemplateSelector idea maps to the type-switch in `BuildFeed`).

**Tech Stack:** .NET 10, Uno.Sdk 6.5.36 Skia desktop, System.Text.Json, xunit. All Phase-1 conventions hold.

**Repo root for all paths/commands:** `C:\Users\Hasan\Downloads\Uno Platform Copy App - Claude`

## Global Constraints

- Spec: [docs/superpowers/specs/2026-07-11-drinkit-v2-design.md](../specs/2026-07-11-drinkit-v2-design.md) §3.3 + Phase 2. Exit: *"home visually matches the EN Main frame section-for-section; every section's content changes when catalog.json changes."*
- Reference for layout: the Figma showcase EN/RU Main frame (see PROGRESS.md session-3 notes; browser screenshots captured 2026-07-11). Section order: hero → tabs → promos → loyalty (kitbox) → "Dasha, want your usual?" → pay-it-forward gift → order again (incl. out-of-stock card) → worth a shot → new for you.
- **No content in code** (Phase-1 rule continues): section titles, promo text, loyalty numbers, product references, campaign title all come from `catalog.json`. UI copy exempt-list additions: `I ran out`, `Come back!`, `days left`, `until the Kitbox` (fixed label fragments around JSON numbers).
- The spec's `user.name` field is **dropped (YAGNI)** — the personalized greeting lives verbatim in the section title (`"Dasha, want your usual?"`), one string in JSON either way.
- Missing images → tinted placeholder (Phase-1 pattern). New sections reuse existing assets as stand-ins (hero → `drinkit_backdrop.png`, promo 1 → `drinkit_hearthands.png`, promo 2 → `drinkit_food_sandwich.png`, gift → `drinkit_hero.png`) — Phase 6 replaces them; they're all JSON-swappable.
- Categories move to lowercase (`coffee`, `not coffee`, `food`, `desserts`) to match the reference tabs; tabs = `for you` + `new` + categories. `new` filters products with badge `"new"`; `for you` shows the feed.
- Build: `dotnet build DrinkItClone/DrinkItClone/DrinkItClone.csproj -f net10.0-desktop --nologo -v q` → `0 Error(s)`. Tests: `dotnet test DrinkItClone/DrinkItClone.Core.Tests/DrinkItClone.Core.Tests.csproj --nologo -v q`.
- App launch for captures: kill `DrinkItClone.exe`, run built exe directly, **sleep 14** (deferred DPI resize), capture via `tools/WinCap/bin/Release/net10.0-windows/wincap.exe DrinkItClone <out.png>` (768×1680).
- Every commit ends with `Co-Authored-By: Claude Fable 5 <noreply@anthropic.com>`.

## File Structure

```
DrinkItClone/DrinkItClone.Core/Models.cs            (modify: +HeroDef, PromoDef, LoyaltyDef, GiftDef, FeedSectionDef; CatalogData +5 props)
DrinkItClone/DrinkItClone.Core/CatalogParser.cs     (modify: feed validation)
DrinkItClone/DrinkItClone.Core/Data/catalog.json    (modify: +hero/promos/loyalty/gift/feed; lowercase categories)
DrinkItClone/DrinkItClone.Core.Tests/CatalogParserTests.cs    (modify: +4 feed validation tests)
DrinkItClone/DrinkItClone.Core.Tests/EmbeddedCatalogTests.cs  (modify: +3 contract tests)
DrinkItClone/DrinkItClone/Presentation/MenuPage.xaml          (rewrite: hero + tabs + feed/grid + floating cart pill)
DrinkItClone/DrinkItClone/Presentation/MenuPage.xaml.cs       (rewrite: tabs, hero, grid; feed dispatch)
DrinkItClone/DrinkItClone/Presentation/MenuPage.Feed.cs       (create: one builder per section type)
```

---

### Task 1: Feed models + validation (TDD)

**Files:**
- Modify: `DrinkItClone/DrinkItClone.Core/Models.cs`
- Modify: `DrinkItClone/DrinkItClone.Core/CatalogParser.cs`
- Test: `DrinkItClone/DrinkItClone.Core.Tests/CatalogParserTests.cs`

**Interfaces:**
- Consumes: Phase-1 `CatalogData`/`CatalogParser.Parse`.
- Produces (used by Tasks 2–4):

```csharp
public sealed class HeroDef    { string Title; string LinkText; string? Image; }
public sealed class PromoDef   { string Id; string Title; string Cta; string? Image; string? Tint; }
public sealed class LoyaltyDef { string Title; int DaysLeft; decimal Remaining; decimal Target; }
public sealed class GiftDef    { string Title; string CardTitle; string Subtitle; string Cta; string? Image; }
public sealed class FeedSectionDef { string Type; string? Title; IReadOnlyList<string> ProductIds; }
// CatalogData gains: HeroDef? Hero; IReadOnlyList<PromoDef> Promos; LoyaltyDef? Loyalty;
//                    GiftDef? Gift; IReadOnlyList<FeedSectionDef> Feed;
```

Valid section types: `promos`, `loyalty`, `productCarousel`, `gift`, `compactList`, `bigCards`.

- [ ] **Step 1: Add failing validation tests**

Append to `CatalogParserTests.cs` (inside the class). These build on `MinimalValid` via `JsonNode` editing (the Phase-1 pattern):

```csharp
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
```

Also this rule pair (loyalty/gift sections require their objects):

```csharp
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
```

- [ ] **Step 2: Run to verify failure**

`dotnet test ... -v q` → FAIL: `Feed`/`Hero`/`Promos`/`Loyalty`/`Gift` not on `CatalogData`.

- [ ] **Step 3: Add models**

Append to `Models.cs` (before `CatalogFormatException`):

```csharp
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
```

And extend `CatalogData`:

```csharp
    public HeroDef? Hero { get; init; }
    public IReadOnlyList<PromoDef> Promos { get; init; } = [];
    public LoyaltyDef? Loyalty { get; init; }
    public GiftDef? Gift { get; init; }
    public IReadOnlyList<FeedSectionDef> Feed { get; init; } = [];
```

- [ ] **Step 4: Add validation**

In `CatalogParser.Parse`, after the products loop and before the `errors.Count` check:

```csharp
        var productIds = data.Products.Select(p => p.Id).ToHashSet();
        var productSectionTypes = new HashSet<string> { "productCarousel", "compactList", "bigCards" };
        var knownSectionTypes = new HashSet<string> { "promos", "loyalty", "gift", "productCarousel", "compactList", "bigCards" };
        foreach (var s in data.Feed)
        {
            if (!knownSectionTypes.Contains(s.Type))
            {
                errors.Add($"feed: unknown section type '{s.Type}'.");
                continue;
            }
            if (productSectionTypes.Contains(s.Type))
            {
                if (s.ProductIds.Count == 0) errors.Add($"feed: '{s.Type}' section needs at least one productId.");
                foreach (var id in s.ProductIds.Where(id => !productIds.Contains(id)))
                    errors.Add($"feed: section '{s.Type}' references unknown product '{id}'.");
            }
            if (s.Type == "promos" && data.Promos.Count == 0) errors.Add("feed: promos section present but no promos defined.");
            if (s.Type == "loyalty" && data.Loyalty is null) errors.Add("feed: loyalty section present but no loyalty object defined.");
            if (s.Type == "gift" && data.Gift is null) errors.Add("feed: gift section present but no gift object defined.");
        }
```

- [ ] **Step 5: Run tests** → all pass (15 + 7 = 22).

- [ ] **Step 6: Commit** `feat: feed models + validation for home feed sections`

---

### Task 2: Author the feed content in catalog.json (TDD)

**Files:**
- Modify: `DrinkItClone/DrinkItClone.Core/Data/catalog.json`
- Test: `DrinkItClone/DrinkItClone.Core.Tests/EmbeddedCatalogTests.cs`

**Interfaces:**
- Produces the content contract Tasks 3–4 render: tabs derive from `categories` (now lowercase); feed of 7 sections in reference order; `babyccino` (unavailable) appears in "order again" to exercise the out-of-stock card.

- [ ] **Step 1: Add failing contract tests**

Append to `EmbeddedCatalogTests.cs`:

```csharp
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
    public void Load_Categories_AreLowercaseReferenceTabs()
    {
        var cat = EmbeddedCatalog.Load();
        Assert.Equal(["coffee", "not coffee", "food", "desserts"], cat.Categories);
    }
```

- [ ] **Step 2: Run** → 3 FAIL.

- [ ] **Step 3: Edit catalog.json**

(a) `"categories": ["coffee", "not coffee", "food", "desserts"]` and every product's `categories` value lowercased (`"Coffee"`→`"coffee"`, `"Not coffee"`→`"not coffee"`, `"Food"`→`"food"`, `"Desserts"`→`"desserts"`).

(b) After `"orderStatus": …` add (all inside the root object):

```jsonc
  "hero": { "title": "Warming you up", "linkText": "More", "image": "drinkit_backdrop.png" },
  "promos": [
    { "id": "friend-drink", "title": "Any drink for 1 for an invited friend", "cta": "Apply", "image": "drinkit_hearthands.png", "tint": "#E4E9F7" },
    { "id": "first-food",   "title": "We gift any portion of food for 1",     "cta": "Apply", "image": "drinkit_food_sandwich.png", "tint": "#F3EFEA" }
  ],
  "loyalty": { "title": "kitbox with gifts", "daysLeft": 29, "remaining": 23.96, "target": 50 },
  "gift": { "title": "pay it forward", "cardTitle": "Gift for a friend", "subtitle": "A nice surprise for someone close", "cta": "Give a gift", "image": "drinkit_hero.png" },
  "feed": [
    { "type": "promos", "title": "promos" },
    { "type": "loyalty" },
    { "type": "productCarousel", "title": "Dasha, want your usual?", "productIds": ["matcha-latte-raspberry", "syrniki-jam", "iced-latte", "classic-croissant"] },
    { "type": "gift" },
    { "type": "productCarousel", "title": "order again", "productIds": ["babyccino", "classic-croissant", "three-cheese-sandwich"] },
    { "type": "compactList", "title": "worth a shot", "productIds": ["drip-box-ethiopia", "tea-tonic-spiced-orange"] },
    { "type": "bigCards", "title": "new for you", "productIds": ["chicken-quinoa-bowl", "panini-ham-cheese"] }
  ]
```

- [ ] **Step 4: Run all tests** → 25 pass (validation would flag any typo'd product id or category).

- [ ] **Step 5: Commit** `feat: home feed content in catalog.json (hero, promos, loyalty, gift, 7 sections)`

---

### Task 3: MenuPage shell — hero, header, tabs, feed/grid switch

**Files:**
- Rewrite: `DrinkItClone/DrinkItClone/Presentation/MenuPage.xaml`
- Rewrite: `DrinkItClone/DrinkItClone/Presentation/MenuPage.xaml.cs`

**Interfaces:**
- Consumes: `Catalog.Data.{Store,Hero,Categories,Products}`, existing `BuildCard(ProductDef)` logic (kept), `Cart`, `Flow`, `Ui`.
- Produces (Task 4 fills it): `StackPanel FeedHost` (x:Name), method `void BuildFeed()` declared `partial`-friendly — implemented in `MenuPage.Feed.cs` as `private void BuildFeed()`. Task 3 ships a stub `BuildFeed()` in MenuPage.xaml.cs that Task 4 **moves** to the new partial file.
- Tab behavior: `ShowTab("for you")` → FeedHost visible, ProductGrid collapsed; any other tab → grid filtered (`new` = badge filter, else category filter).

- [ ] **Step 1: Rewrite MenuPage.xaml**

```xml
<Page x:Class="DrinkItClone.Presentation.MenuPage"
      xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
      xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
      Background="White">

  <Grid>
    <!-- one scrolling surface: hero → tabs → feed or grid -->
    <ScrollViewer x:Name="FeedScroll">
      <StackPanel>

        <!-- full-bleed campaign hero; fake status bar + store header overlay on top of it -->
        <Grid x:Name="HeroHost" Height="430">
          <Image x:Name="HeroImage" Stretch="UniformToFill" />
          <!-- soft dark top gradient so the light status/header text reads on any photo -->
          <Rectangle VerticalAlignment="Top" Height="120" IsHitTestVisible="False">
            <Rectangle.Fill>
              <LinearGradientBrush StartPoint="0,0" EndPoint="0,1">
                <GradientStop Color="#66000000" Offset="0" />
                <GradientStop Color="#00000000" Offset="1" />
              </LinearGradientBrush>
            </Rectangle.Fill>
          </Rectangle>

          <StackPanel VerticalAlignment="Top">
            <!-- status bar (light over hero) -->
            <Grid Padding="28,8,14,0">
              <TextBlock Text="10:56" Foreground="White" FontSize="13" FontWeight="SemiBold" HorizontalAlignment="Left" />
              <Border Width="94" Height="21" CornerRadius="11" Background="#0A0A0A" HorizontalAlignment="Center" />
              <StackPanel Orientation="Horizontal" Spacing="4" HorizontalAlignment="Right" VerticalAlignment="Center">
                <TextBlock Text="LTE" Foreground="White" FontSize="11" VerticalAlignment="Center" />
                <Border Width="22" Height="11" CornerRadius="3" BorderBrush="#80FFFFFF" BorderThickness="1" Padding="1.5">
                  <Rectangle Fill="White" RadiusX="1" RadiusY="1" HorizontalAlignment="Left" Width="13" />
                </Border>
              </StackPanel>
            </Grid>

            <!-- store header: logo + name/hours left, avatar right -->
            <Grid Padding="16,10,16,0">
              <Grid.ColumnDefinitions>
                <ColumnDefinition Width="Auto" />
                <ColumnDefinition Width="*" />
                <ColumnDefinition Width="Auto" />
              </Grid.ColumnDefinitions>
              <Border Grid.Column="0" Width="42" Height="42" CornerRadius="21" Background="#1F47D7" Tapped="OnStoresTapped">
                <TextBlock Text="🐋" FontSize="19" HorizontalAlignment="Center" VerticalAlignment="Center" />
              </Border>
              <StackPanel Grid.Column="1" Margin="10,2,0,0" Spacing="1" Background="Transparent"
                          x:Name="StoreSelector" Tapped="OnStoresTapped">
                <TextBlock x:Name="StoreNameText" Foreground="White" FontSize="15" FontWeight="SemiBold" />
                <TextBlock x:Name="StoreHoursText" Foreground="#CCFFFFFF" FontSize="12" />
              </StackPanel>
              <Border Grid.Column="2" Width="42" Height="42" CornerRadius="21" Background="#E8FFFFFF" Tapped="OnAvatarTapped">
                <TextBlock Text="👤" FontSize="18" HorizontalAlignment="Center" VerticalAlignment="Center" />
              </Border>
            </Grid>
          </StackPanel>

          <!-- campaign title + link, bottom center of hero -->
          <StackPanel VerticalAlignment="Bottom" Spacing="3" Margin="0,0,0,26" Background="Transparent" Tapped="OnHeroTapped">
            <TextBlock x:Name="HeroTitleText" Foreground="White" FontSize="23" HorizontalAlignment="Center" />
            <TextBlock x:Name="HeroLinkText" Foreground="#D9FFFFFF" FontSize="13" HorizontalAlignment="Center" />
          </StackPanel>
        </Grid>

        <!-- text category tabs (built in code-behind) -->
        <ScrollViewer HorizontalScrollBarVisibility="Hidden" HorizontalScrollMode="Enabled"
                      VerticalScrollMode="Disabled" Padding="20,14,0,4" Background="White">
          <StackPanel x:Name="TabsPanel" Orientation="Horizontal" Spacing="22" />
        </ScrollViewer>

        <!-- 'for you': sectioned feed (built in MenuPage.Feed.cs) -->
        <StackPanel x:Name="FeedHost" Padding="0,6,0,96" Background="White" />

        <!-- other tabs: filtered product grid -->
        <Grid x:Name="ProductGrid" RowSpacing="12" ColumnSpacing="12" Margin="14,8,14,96" Visibility="Collapsed">
          <Grid.ColumnDefinitions>
            <ColumnDefinition Width="*" />
            <ColumnDefinition Width="*" />
          </Grid.ColumnDefinitions>
          <Grid.RowDefinitions>
            <RowDefinition Height="Auto" />
            <RowDefinition Height="Auto" />
            <RowDefinition Height="Auto" />
            <RowDefinition Height="Auto" />
          </Grid.RowDefinitions>
        </Grid>

      </StackPanel>
    </ScrollViewer>

    <!-- floating cart pill -->
    <Border x:Name="CartPill" Background="#1F47D7" CornerRadius="28" Height="56" VerticalAlignment="Bottom"
            Margin="20,0,20,18" Visibility="Collapsed" Tapped="OnCartTapped">
      <Grid Padding="20,0">
        <TextBlock x:Name="CartCountText" Foreground="White" FontSize="15" FontWeight="SemiBold"
                   VerticalAlignment="Center" HorizontalAlignment="Left" />
        <TextBlock x:Name="CartTotalText" Foreground="White" FontSize="15" FontWeight="SemiBold"
                   VerticalAlignment="Center" HorizontalAlignment="Right" />
      </Grid>
    </Border>
  </Grid>
</Page>
```

(The old wordmark header, gift 🎁 and pin 📍 buttons are gone per the reference; Refer is reachable through the gift feed section's CTA, Stores through the store header.)

- [ ] **Step 2: Rewrite MenuPage.xaml.cs**

```csharp
using DrinkItClone.Core;
using DrinkItClone.Services;
using Microsoft.UI;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using Windows.UI;

namespace DrinkItClone.Presentation;

public sealed partial class MenuPage : Page
{
    private const string TabForYou = "for you";
    private const string TabNew = "new";

    private string _tab = TabForYou;

    public MenuPage()
    {
        this.InitializeComponent();
        Loaded += (_, _) =>
        {
            Cart.Changed += UpdateCartPill;
            UpdateCartPill();
            ApplyHeader();
            BuildTabs();
            ShowTab(_tab);
            Ui.AnimateEntrance((FrameworkElement)Content);
            Ui.PressFeedback(CartPill, StoreSelector);
            Flow.RootNavigator = this.Navigator();
            Flow.Log(nameof(MenuPage), "page", "loaded");
        };
        Unloaded += (_, _) => Cart.Changed -= UpdateCartPill;
    }

    protected override void OnNavigatedTo(Microsoft.UI.Xaml.Navigation.NavigationEventArgs e)
    {
        base.OnNavigatedTo(e);
        Flow.Log(nameof(MenuPage), "page", "shown");
    }

    private void ApplyHeader()
    {
        StoreNameText.Text = Catalog.Data.Store.Name;
        StoreHoursText.Text = $"until {Catalog.Data.Store.OpenUntil}";
        var hero = Catalog.Data.Hero;
        HeroTitleText.Text = hero?.Title ?? "";
        HeroLinkText.Text = hero?.LinkText ?? "";
        HeroImage.Source = hero?.Image is string img
            ? new BitmapImage(new Uri($"ms-appx:///Assets/{img}"))
            : null;
    }

    private IReadOnlyList<string> Tabs => [TabForYou, TabNew, .. Catalog.Categories];

    private void BuildTabs()
    {
        TabsPanel.Children.Clear();
        foreach (var tab in Tabs)
        {
            var selected = tab == _tab;
            var text = new TextBlock
            {
                Text = tab, FontSize = 17,
                FontWeight = selected ? Microsoft.UI.Text.FontWeights.SemiBold : Microsoft.UI.Text.FontWeights.Normal,
                Foreground = new SolidColorBrush(selected ? Color.FromArgb(255, 30, 30, 30) : Color.FromArgb(255, 167, 175, 190)),
            };
            var hit = new Border { Background = new SolidColorBrush(Colors.Transparent), Padding = new Thickness(0, 2, 0, 8), Child = text };
            hit.Tapped += (_, _) =>
            {
                _tab = tab;
                Flow.Log(nameof(MenuPage), $"tab:{tab}", "select");
                BuildTabs();
                ShowTab(tab);
            };
            Ui.PressFeedback(hit);
            TabsPanel.Children.Add(hit);
        }
    }

    private void ShowTab(string tab)
    {
        if (tab == TabForYou)
        {
            FeedHost.Visibility = Visibility.Visible;
            ProductGrid.Visibility = Visibility.Collapsed;
            BuildFeed();
            return;
        }
        FeedHost.Visibility = Visibility.Collapsed;
        ProductGrid.Visibility = Visibility.Visible;
        BuildGrid(tab);
    }

    private void BuildGrid(string tab)
    {
        ProductGrid.Children.Clear();
        var items = (tab == TabNew
            ? Catalog.Products.Where(p => p.Badges.Contains("new"))
            : Catalog.Products.Where(p => p.Categories.Contains(tab))).ToList();
        if (items.Count == 0)
        {
            var empty = new TextBlock
            {
                Text = "Nothing here yet — new drinks coming soon",
                FontSize = 14, Foreground = new SolidColorBrush(Color.FromArgb(255, 138, 147, 166)),
                HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 48, 0, 0),
            };
            Grid.SetColumnSpan(empty, 2);
            ProductGrid.Children.Add(empty);
            return;
        }
        for (var i = 0; i < items.Count; i++)
        {
            var card = BuildCard(items[i]);
            Grid.SetRow(card, i / 2);
            Grid.SetColumn(card, i % 2);
            ProductGrid.Children.Add(card);
        }
    }

    // BuildCard(ProductDef) — keep the Phase-1 implementation verbatim (placeholder tile,
    // unavailable opacity + blocked tap, price from Sizes[0], nav to DrinkitProduct).

    private void UpdateCartPill()
    {
        CartPill.Visibility = Cart.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
        CartCountText.Text = $"Cart · {Cart.Count}";
        CartTotalText.Text = Cart.Total.ToString("0.0");
    }

    private void OnHeroTapped(object sender, TappedRoutedEventArgs e)
        => Flow.Log(nameof(MenuPage), "hero", "tap", $"campaign={HeroTitleText.Text}");

    private void OnAvatarTapped(object sender, TappedRoutedEventArgs e)
        => Flow.Log(nameof(MenuPage), "avatar", "tap");

    private void OnCartTapped(object sender, TappedRoutedEventArgs e)
        => Flow.Navigate(this, "cart-pill", "CartPage", $"count={Cart.Count} total={Cart.Total:0.0#}");

    private void OnStoresTapped(object sender, TappedRoutedEventArgs e)
        => Flow.Navigate(this, "store-header", "Stores");

    private void OnReferTapped(object sender, TappedRoutedEventArgs e)
        => Flow.Navigate(this, "gift-cta", "Refer");
}
```

Plus a temporary stub at the bottom of the class (Task 4 deletes it when creating the partial):

```csharp
    private void BuildFeed()
    {
        FeedHost.Children.Clear(); // sections arrive in Task 4 (MenuPage.Feed.cs)
    }
```

**Keep `BuildCard` verbatim from the Phase-1 file** (copy it across — it is referenced by `BuildGrid`).

- [ ] **Step 3: Build + capture**

Build (expect `0 Error(s)`), launch with `DRINKIT_SEED=1`, sleep 14, capture `docs/evidence/phase2-shell.png`. Expected: hero (backdrop photo) with white status bar/store header/campaign title, tab row (`for you` active dark, others gray), empty white area below (feed stub), cart pill floating. Tap-test not needed (autowalk in Task 5).

Also capture `coffee` tab visually? Not scriptable without clicks — skip; grid logic is unchanged from Phase 1 and autowalk still opens product pages via routes.

- [ ] **Step 4: Commit** `feat: home shell — full-bleed hero, store header, text tabs, feed/grid switch`

---

### Task 4: Feed section renderers

**Files:**
- Create: `DrinkItClone/DrinkItClone/Presentation/MenuPage.Feed.cs`
- Modify: `DrinkItClone/DrinkItClone/Presentation/MenuPage.xaml.cs` (delete the `BuildFeed` stub)

**Interfaces:**
- Consumes: `FeedHost`, `Catalog.Data.{Feed,Promos,Loyalty,Gift}`, `Catalog.Products`/`Modifier`/`PriceOf`/`DisplayImage`, `Cart.Add`, `Flow`, `Ui.PressFeedback`, `OnReferTapped` semantics (gift CTA navigates to Refer via `Flow.Navigate(this, "gift-cta", "Refer")`).
- Produces: `private void BuildFeed()` in the partial class; helper `private static Color Hex(string)` local to the partial.

- [ ] **Step 1: Create MenuPage.Feed.cs**

```csharp
using DrinkItClone.Core;
using DrinkItClone.Services;
using Microsoft.UI;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using Windows.UI;

namespace DrinkItClone.Presentation;

// Feed section renderers for the "for you" home tab. One builder per catalog feed type.
public sealed partial class MenuPage
{
    private static readonly Color Ink = Color.FromArgb(255, 30, 30, 30);
    private static readonly Color CardBg = Color.FromArgb(255, 241, 244, 249);
    private static readonly Color Blue = Color.FromArgb(255, 31, 71, 215);
    private static readonly Color DimText = Color.FromArgb(255, 138, 147, 166);

    private static Color Hex(string hex)
    {
        var v = hex.TrimStart('#');
        return Color.FromArgb(255, Convert.ToByte(v[..2], 16), Convert.ToByte(v[2..4], 16), Convert.ToByte(v[4..6], 16));
    }

    private void BuildFeed()
    {
        FeedHost.Children.Clear();
        foreach (var section in Catalog.Data.Feed)
        {
            switch (section.Type)
            {
                case "promos": AddSection(section.Title, BuildPromosRow()); break;
                case "loyalty": AddSection(Catalog.Data.Loyalty!.Title, BuildLoyaltyCard()); break;
                case "gift": AddSection(Catalog.Data.Gift!.Title, BuildGiftCard()); break;
                case "productCarousel": AddSection(section.Title, BuildProductCarousel(section)); break;
                case "compactList": AddSection(section.Title, BuildCompactRow(section)); break;
                case "bigCards": AddSection(section.Title, BuildBigCardsRow(section)); break;
            }
        }
        Flow.Log(nameof(MenuPage), "feed", "built", $"sections={FeedHost.Children.Count}");
    }

    private void AddSection(string? title, UIElement body)
    {
        var panel = new StackPanel { Spacing = 10, Margin = new Thickness(0, 10, 0, 10) };
        if (!string.IsNullOrEmpty(title))
        {
            panel.Children.Add(new TextBlock
            {
                Text = title, FontSize = 17, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold,
                Foreground = new SolidColorBrush(Ink), Margin = new Thickness(20, 0, 20, 0),
            });
        }
        panel.Children.Add(body);
        FeedHost.Children.Add(panel);
    }

    private static ScrollViewer HorizontalRow(StackPanel content)
    {
        content.Orientation = Orientation.Horizontal;
        content.Spacing = 10;
        content.Padding = new Thickness(20, 0, 20, 0);
        return new ScrollViewer
        {
            HorizontalScrollBarVisibility = ScrollBarVisibility.Hidden,
            HorizontalScrollMode = ScrollMode.Enabled,
            VerticalScrollMode = ScrollMode.Disabled,
            Content = content,
        };
    }

    private static Image? AssetImage(string? file, double height)
        => file is null ? null : new Image
        {
            Source = new BitmapImage(new Uri($"ms-appx:///Assets/{file}")),
            Height = height, Stretch = Stretch.Uniform,
        };

    // ---- promos: horizontal cards with title + illustration + Apply pill ----
    private UIElement BuildPromosRow()
    {
        var row = new StackPanel();
        foreach (var promo in Catalog.Data.Promos)
        {
            var grid = new Grid { Padding = new Thickness(14, 12, 14, 12) };
            grid.Children.Add(new TextBlock
            {
                Text = promo.Title, FontSize = 13, TextWrapping = TextWrapping.Wrap, MaxWidth = 200,
                Foreground = new SolidColorBrush(Ink), VerticalAlignment = VerticalAlignment.Top,
                HorizontalAlignment = HorizontalAlignment.Left,
            });
            if (AssetImage(promo.Image, 74) is Image img)
            {
                img.HorizontalAlignment = HorizontalAlignment.Right;
                img.VerticalAlignment = VerticalAlignment.Bottom;
                grid.Children.Add(img);
            }
            var apply = new Border
            {
                Background = new SolidColorBrush(Colors.White), CornerRadius = new CornerRadius(16),
                Padding = new Thickness(16, 7, 16, 7),
                HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Bottom,
                Child = new TextBlock { Text = promo.Cta, FontSize = 13, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold, Foreground = new SolidColorBrush(Blue) },
            };
            apply.Tapped += (_, e) => { e.Handled = true; Flow.Log(nameof(MenuPage), $"promo:{promo.Id}", "apply"); };
            Ui.PressFeedback(apply);
            grid.Children.Add(apply);

            row.Children.Add(new Border
            {
                Width = 252, Height = 160, CornerRadius = new CornerRadius(20),
                Background = new SolidColorBrush(promo.Tint is null ? CardBg : Hex(promo.Tint)),
                Child = grid,
            });
        }
        return HorizontalRow(row);
    }

    // ---- loyalty: kitbox progress card ----
    private UIElement BuildLoyaltyCard()
    {
        var l = Catalog.Data.Loyalty!;
        var panel = new StackPanel { Spacing = 6, Padding = new Thickness(16, 14, 16, 16) };
        panel.Children.Add(new TextBlock
        {
            Text = $"⏱ {l.DaysLeft} days left", FontSize = 12, Foreground = new SolidColorBrush(DimText),
        });
        panel.Children.Add(new TextBlock
        {
            Text = $"{l.Remaining:0.0#} more", FontSize = 22, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold,
            Foreground = new SolidColorBrush(Ink),
        });
        panel.Children.Add(new TextBlock
        {
            Text = "until the Kitbox", FontSize = 14, Foreground = new SolidColorBrush(Ink), Margin = new Thickness(0, -4, 0, 6),
        });

        var fraction = l.Target <= 0 ? 0 : Math.Clamp((double)(1 - l.Remaining / l.Target), 0.02, 1.0);
        var track = new Grid { Height = 10 };
        track.Children.Add(new Border { Background = new SolidColorBrush(Color.FromArgb(255, 222, 229, 240)), CornerRadius = new CornerRadius(5) });
        var fill = new Border
        {
            Background = new SolidColorBrush(Blue), CornerRadius = new CornerRadius(5),
            HorizontalAlignment = HorizontalAlignment.Left,
        };
        track.SizeChanged += (_, _) => fill.Width = track.ActualWidth * fraction;
        track.Children.Add(fill);
        var progressRow = new Grid();
        progressRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        progressRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        progressRow.Children.Add(track);
        var giftIcon = new TextBlock { Text = "🎁", FontSize = 15, Margin = new Thickness(8, -4, 0, 0) };
        Grid.SetColumn(giftIcon, 1);
        progressRow.Children.Add(giftIcon);
        panel.Children.Add(progressRow);

        return new Border
        {
            Background = new SolidColorBrush(CardBg), CornerRadius = new CornerRadius(20),
            Margin = new Thickness(20, 0, 20, 0), Child = panel,
        };
    }

    // ---- gift: pay-it-forward card ----
    private UIElement BuildGiftCard()
    {
        var g = Catalog.Data.Gift!;
        var grid = new Grid { Padding = new Thickness(16, 14, 16, 14), ColumnSpacing = 14 };
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

        var circle = new Border
        {
            Width = 118, Height = 118, CornerRadius = new CornerRadius(59),
            Background = new SolidColorBrush(CardBg),
            Child = AssetImage(g.Image, 118) is Image img ? img : new TextBlock { Text = "🎁", FontSize = 40, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center },
        };
        if (circle.Child is Image ci) ci.Stretch = Stretch.UniformToFill;
        grid.Children.Add(circle);

        var right = new StackPanel { Spacing = 4, VerticalAlignment = VerticalAlignment.Center };
        right.Children.Add(new TextBlock { Text = g.CardTitle, FontSize = 16, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold, Foreground = new SolidColorBrush(Ink) });
        right.Children.Add(new TextBlock { Text = g.Subtitle, FontSize = 12.5, TextWrapping = TextWrapping.Wrap, Foreground = new SolidColorBrush(DimText) });
        var cta = new Border
        {
            Background = new SolidColorBrush(Blue), CornerRadius = new CornerRadius(19),
            Padding = new Thickness(20, 9, 20, 9), HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 8, 0, 0),
            Child = new TextBlock { Text = g.Cta, FontSize = 13.5, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold, Foreground = new SolidColorBrush(Colors.White) },
        };
        cta.Tapped += (_, _) => Flow.Navigate(this, "gift-cta", "Refer");
        Ui.PressFeedback(cta);
        right.Children.Add(cta);
        Grid.SetColumn(right, 1);
        grid.Children.Add(right);

        return new Border { Margin = new Thickness(20, 0, 20, 0), Child = grid };
    }

    // ---- productCarousel: small cards; unavailable products render the out-of-stock state ----
    private UIElement BuildProductCarousel(FeedSectionDef section)
    {
        var row = new StackPanel();
        foreach (var id in section.ProductIds)
        {
            var p = Catalog.Products.First(x => x.Id == id);
            row.Children.Add(BuildCarouselCard(p));
        }
        return HorizontalRow(row);
    }

    private Border BuildCarouselCard(ProductDef p)
    {
        var panel = new StackPanel { Spacing = 6, Padding = new Thickness(10, 10, 10, 12) };

        var imageHost = new Grid { Height = 92 };
        var displayImage = Catalog.DisplayImage(p);
        if (displayImage is null)
        {
            imageHost.Children.Add(new TextBlock { Text = "☕", FontSize = 30, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center });
        }
        else
        {
            imageHost.Children.Add(new Image
            {
                Source = new BitmapImage(new Uri($"ms-appx:///Assets/{displayImage}")),
                Stretch = Stretch.Uniform, Opacity = p.Available ? 1.0 : 0.35,
            });
        }
        if (!p.Available)
        {
            imageHost.Children.Add(new Border
            {
                Background = new SolidColorBrush(Color.FromArgb(200, 120, 126, 140)), CornerRadius = new CornerRadius(11),
                Padding = new Thickness(10, 4, 10, 4), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
                Child = new TextBlock { Text = "I ran out", FontSize = 11.5, Foreground = new SolidColorBrush(Colors.White) },
            });
        }
        panel.Children.Add(imageHost);

        panel.Children.Add(new TextBlock
        {
            Text = p.Name, FontSize = 12.5, TextWrapping = TextWrapping.Wrap, MaxLines = 2, Height = 34,
            Foreground = new SolidColorBrush(p.Available ? Ink : DimText),
        });

        if (p.Available)
        {
            var bottom = new Grid();
            bottom.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            bottom.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            bottom.Children.Add(new TextBlock
            {
                Text = p.Sizes[0].Price.ToString("0.0"), FontSize = 13, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold,
                Foreground = new SolidColorBrush(Ink), VerticalAlignment = VerticalAlignment.Center,
            });
            var plus = new Border
            {
                Width = 30, Height = 30, CornerRadius = new CornerRadius(15), Background = new SolidColorBrush(Colors.White),
                Child = new TextBlock { Text = "+", FontSize = 16, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, Foreground = new SolidColorBrush(Ink) },
            };
            plus.Tapped += (_, e) =>
            {
                e.Handled = true;
                Cart.Add(p.Name, p.Sizes[0].Id, p.Sizes[0].Price, Catalog.DisplayImage(p) ?? "");
                Flow.Log(nameof(MenuPage), $"feed-plus:{p.Id}", "add-to-cart", $"total={Cart.Total:0.0#}");
            };
            Ui.PressFeedback(plus);
            Grid.SetColumn(plus, 1);
            bottom.Children.Add(plus);
            panel.Children.Add(bottom);
        }
        else
        {
            var comeBack = new Border
            {
                Background = new SolidColorBrush(Colors.White), CornerRadius = new CornerRadius(15),
                Padding = new Thickness(12, 6, 12, 6), HorizontalAlignment = HorizontalAlignment.Left,
                Child = new TextBlock { Text = "Come back!", FontSize = 12, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold, Foreground = new SolidColorBrush(Ink) },
            };
            comeBack.Tapped += (_, e) => { e.Handled = true; Flow.Log(nameof(MenuPage), $"feed-notify:{p.Id}", "notify-me"); };
            Ui.PressFeedback(comeBack);
            panel.Children.Add(comeBack);
        }

        var card = new Border { Width = 128, CornerRadius = new CornerRadius(18), Background = new SolidColorBrush(CardBg), Child = panel };
        card.Tapped += (_, _) =>
        {
            if (!p.Available) { Flow.Log(nameof(MenuPage), $"feed-card:{p.Id}", "blocked", "unavailable"); return; }
            Catalog.Selected = p;
            Flow.Navigate(this, $"feed-card:{p.Id}", "DrinkitProduct");
        };
        Ui.PressFeedback(card);
        return card;
    }

    // ---- compactList: wide icon + name + price cards ----
    private UIElement BuildCompactRow(FeedSectionDef section)
    {
        var row = new StackPanel();
        foreach (var id in section.ProductIds)
        {
            var p = Catalog.Products.First(x => x.Id == id);
            var grid = new Grid { Padding = new Thickness(12, 10, 12, 10), ColumnSpacing = 12 };
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var displayImage = Catalog.DisplayImage(p);
            grid.Children.Add(new Border
            {
                Width = 54, Height = 54, CornerRadius = new CornerRadius(12), Background = new SolidColorBrush(Colors.White),
                Child = displayImage is null
                    ? new TextBlock { Text = "☕", FontSize = 22, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center }
                    : new Image { Source = new BitmapImage(new Uri($"ms-appx:///Assets/{displayImage}")), Stretch = Stretch.Uniform, Margin = new Thickness(6) },
            });

            var mid = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Spacing = 2 };
            mid.Children.Add(new TextBlock { Text = p.Name, FontSize = 13.5, TextWrapping = TextWrapping.Wrap, MaxLines = 2, Foreground = new SolidColorBrush(Ink) });
            mid.Children.Add(new TextBlock { Text = p.Sizes[0].Price.ToString("0.0"), FontSize = 12.5, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold, Foreground = new SolidColorBrush(DimText) });
            Grid.SetColumn(mid, 1);
            grid.Children.Add(mid);

            var chevron = new TextBlock { Text = "›", FontSize = 20, Foreground = new SolidColorBrush(DimText), VerticalAlignment = VerticalAlignment.Center };
            Grid.SetColumn(chevron, 2);
            grid.Children.Add(chevron);

            var card = new Border { Width = 300, CornerRadius = new CornerRadius(16), Background = new SolidColorBrush(CardBg), Child = grid };
            card.Tapped += (_, _) =>
            {
                Catalog.Selected = p;
                Flow.Navigate(this, $"feed-compact:{p.Id}", "DrinkitProduct");
            };
            Ui.PressFeedback(card);
            row.Children.Add(card);
        }
        return HorizontalRow(row);
    }

    // ---- bigCards: large photo cards ----
    private UIElement BuildBigCardsRow(FeedSectionDef section)
    {
        var row = new StackPanel();
        foreach (var id in section.ProductIds)
        {
            var p = Catalog.Products.First(x => x.Id == id);
            var panel = new StackPanel();
            var displayImage = Catalog.DisplayImage(p);
            panel.Children.Add(new Border
            {
                Height = 250, CornerRadius = new CornerRadius(20, 20, 0, 0),
                Background = new SolidColorBrush(Color.FromArgb(255, 226, 232, 242)),
                Child = displayImage is null
                    ? new TextBlock { Text = "🥣", FontSize = 46, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center }
                    : new Image { Source = new BitmapImage(new Uri($"ms-appx:///Assets/{displayImage}")), Stretch = Stretch.UniformToFill },
            });

            var info = new Grid { Padding = new Thickness(14, 10, 14, 14) };
            info.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            info.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            var left = new StackPanel { Spacing = 4 };
            left.Children.Add(new TextBlock { Text = p.Name, FontSize = 14.5, TextWrapping = TextWrapping.Wrap, MaxLines = 2, Foreground = new SolidColorBrush(Ink) });
            left.Children.Add(new TextBlock { Text = p.Sizes[0].Price.ToString("0.0"), FontSize = 13.5, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold, Foreground = new SolidColorBrush(Ink) });
            info.Children.Add(left);
            var plus = new Border
            {
                Width = 34, Height = 34, CornerRadius = new CornerRadius(17), Background = new SolidColorBrush(Colors.White),
                VerticalAlignment = VerticalAlignment.Bottom,
                Child = new TextBlock { Text = "+", FontSize = 18, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, Foreground = new SolidColorBrush(Ink) },
            };
            plus.Tapped += (_, e) =>
            {
                e.Handled = true;
                Cart.Add(p.Name, p.Sizes[0].Id, p.Sizes[0].Price, Catalog.DisplayImage(p) ?? "");
                Flow.Log(nameof(MenuPage), $"feed-plus:{p.Id}", "add-to-cart", $"total={Cart.Total:0.0#}");
            };
            Ui.PressFeedback(plus);
            Grid.SetColumn(plus, 1);
            info.Children.Add(plus);
            panel.Children.Add(new Border { Background = new SolidColorBrush(CardBg), CornerRadius = new CornerRadius(0, 0, 20, 20), Child = info });

            var card = new Border { Width = 320, CornerRadius = new CornerRadius(20), Child = panel };
            card.Tapped += (_, _) =>
            {
                Catalog.Selected = p;
                Flow.Navigate(this, $"feed-big:{p.Id}", "DrinkitProduct");
            };
            Ui.PressFeedback(card);
            row.Children.Add(card);
        }
        return HorizontalRow(row);
    }
}
```

- [ ] **Step 2: Delete the `BuildFeed` stub** from `MenuPage.xaml.cs`.

- [ ] **Step 3: Build + capture feed top and verify**

Build → 0 errors. Launch `DRINKIT_SEED=1`, sleep 14, capture `docs/evidence/phase2-feed-top.png`. Compare against the EN Main frame: hero/header, tabs, promos with Apply, loyalty card. Section-for-section layout match expected (assets are stand-ins).

The feed's lower sections can't be captured without scrolling; verify their construction via the flow log instead: `grep "feed" "$TEMP/drinkit-flow.log"` → `feed built sections=7`.

- [ ] **Step 4: Commit** `feat: home feed sections — promos, loyalty, carousels, gift, out-of-stock`

---

### Task 5: Exit gate — tests, autowalk, captures, docs

**Files:**
- Modify: `PROGRESS.md`

- [ ] **Step 1: Full tests + build**: 25 tests pass, app builds 0 errors.

- [ ] **Step 2: Autowalk regression**: run with `DRINKIT_AUTOWALK=1`, expect all navs OK + `run complete` + `feed built sections=7` in the flow log, no FAILED/EXCEPTION.

- [ ] **Step 3: Content-literal sweep** (Phase-1 command + new terms `Warming|kitbox|Dasha|Kitbox target|pay it forward|Gift for a friend`): zero hits in `Presentation Services App.xaml.cs Styles` (the fixed fragments `days left`, `until the Kitbox`, `I ran out`, `Come back!`, `more` are exempt UI copy).

- [ ] **Step 4: Captures**: `phase2-feed-top.png` (feed state), plus re-capture all 7 routes as `phase2-final-*.png` with the Phase-1 loop. Verify no regressions on non-menu pages.

- [ ] **Step 5: PROGRESS.md** new section `## Phase 2 — Home feed (2026-07-11)` summarizing sections built, JSON-driven proof (content edit → UI change), known stand-in assets.

- [ ] **Step 6: Final commit** `feat: Phase 2 complete — home is Drinkit's sectioned feed`

---

## Self-Review Notes

- **Spec §3.3 MenuPage row**: hero full-bleed behind status bar ✅ (status bar lives inside HeroHost); tabs scroll with content ✅; category tap → filtered grid, "for you" → feed ✅; cart pill overlays ✅. Badges ("new" tab) covered via `BuildGrid`.
- **Out-of-stock**: card state + blocked tap in `BuildCarouselCard`; grid cards keep the Phase-1 dimmed treatment.
- **Type consistency**: `FeedSectionDef.Type/Title/ProductIds` used identically in parser and renderers; `Catalog.Data.Feed/Hero/Promos/Loyalty/Gift` match Task 1's `CatalogData` additions.
- **Known simplifications** (documented, deliberate): hero photo/promo/gift images are stand-in assets (Phase 6); the ProductGrid keeps max 4 row definitions — food category has 4 products = 2 rows, fine; `MaxLines` on TextBlock requires `TextWrapping.Wrap` (set everywhere used).
