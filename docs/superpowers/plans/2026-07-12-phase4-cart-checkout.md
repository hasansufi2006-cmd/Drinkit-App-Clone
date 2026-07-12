# Phase 4 — Cart & Checkout Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Rebuild the cart into Drinkit's sectioned checkout — store + prep-time header, per-item modifier lines, "tastier together" upsell that adds in place, discounts card, the "photo on receipt" feature card, and a payment-method selector — all content from `catalog.json`.

**Architecture:** `CatalogData` gains a `cart` config object (`CartConfigDef`: upsell / discount / photoOnReceipt / payment) with validation and tests. `CartPage.xaml` gets a store/prep header and a `SectionsPanel` below the items inside the same scroll; section builders live in a new partial `CartPage.Sections.cs` (mirroring `MenuPage.Feed.cs`). Cart item rows render grouped modifier sub-lines from `CartItem.Modifiers` (Phase 3 data). The pay bar's Mastercard chip becomes the JSON-labelled "Add card" selector.

**Tech Stack:** .NET 10, Uno.Sdk 6.5.36 Skia desktop, System.Text.Json, xunit. All prior conventions hold (capture harness sleep 14, sweep rules, commit trailer `Co-Authored-By: Claude Fable 5 <noreply@anthropic.com>`).

**Repo root:** `C:\Users\Hasan\Downloads\Uno Platform Copy App - Claude`

## Global Constraints

- Spec Phase 4 exit: *"cart matches EN Cart frame section-for-section; totals include modifiers."* (Totals already include modifiers since Phase 3 — this phase renders them.)
- No content literals in code. New exempt UI copy fragments: `we'll prepare it in ~`, `min`, `×` (quantity glyph), `Your cart is empty`, `Pay`.
- Seed invariant stays 17.5 + 9.0 = 26.5. A new `DRINKIT_SEED_MODS=1` env hook additionally seeds the modifier-bearing custom raspberry (19.65) so captures can show modifier lines without disturbing the base seed.
- Reference: EN/RU Cart frame — header (store, prep ~N min) → items with modifier lines → "tastier together" → "discounts and promotions" → "photo on receipt" → payment selector + Pay.

## File Structure

```
DrinkItClone/DrinkItClone.Core/Models.cs               (modify: cart config defs + CatalogData.CartConfig)
DrinkItClone/DrinkItClone.Core/CatalogParser.cs        (modify: upsell ref validation)
DrinkItClone/DrinkItClone.Core/Data/catalog.json       (modify: "cart" object)
DrinkItClone/DrinkItClone.Core.Tests/CatalogParserTests.cs   (modify: +2 tests)
DrinkItClone/DrinkItClone.Core.Tests/EmbeddedCatalogTests.cs (modify: +1 contract test)
DrinkItClone/DrinkItClone/Presentation/CartPage.xaml         (modify: header + sections host + payment chip)
DrinkItClone/DrinkItClone/Presentation/CartPage.xaml.cs      (modify: header text, modifier lines, Ui.Asset)
DrinkItClone/DrinkItClone/Presentation/CartPage.Sections.cs  (create: upsell/discount/photo builders)
DrinkItClone/DrinkItClone/App.xaml.cs                        (modify: DRINKIT_SEED_MODS hook)
```

---

### Task 1: Cart config in Core + catalog content (TDD)

**Files:**
- Modify: `Models.cs`, `CatalogParser.cs`, `Data/catalog.json`
- Test: `CatalogParserTests.cs`, `EmbeddedCatalogTests.cs`

**Interfaces (produced):**

```csharp
public sealed class CartUpsellDef  { string Title; IReadOnlyList<string> ProductIds; }
public sealed class CartDiscountDef{ string Title; string Text; string? Tint; }
public sealed class CartPhotoDef   { string Title; string Text; string Cta; }
public sealed class CartPaymentDef { string AddLabel; }
public sealed class CartConfigDef  { CartUpsellDef? Upsell; CartDiscountDef? Discount;
                                     CartPhotoDef? PhotoOnReceipt; CartPaymentDef? Payment; }
// CatalogData: [JsonPropertyName("cart")] public CartConfigDef? CartConfig { get; init; }
```

- [ ] **Step 1: Failing tests**

Append to `CatalogParserTests.cs`:

```csharp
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
```

Append to `EmbeddedCatalogTests.cs`:

```csharp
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
```

- [ ] **Step 2: Run** → FAIL (`CartConfig` missing).

- [ ] **Step 3: Implement models** — append to `Models.cs` (add `using System.Text.Json.Serialization;` at top):

```csharp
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
```

and on `CatalogData`:

```csharp
    [JsonPropertyName("cart")]
    public CartConfigDef? CartConfig { get; init; }
```

Validation in `CatalogParser.Parse` (after the feed loop):

```csharp
        if (data.CartConfig?.Upsell is { } upsell)
        {
            foreach (var id in upsell.ProductIds.Where(id => !productIds.Contains(id)))
                errors.Add($"cart.upsell references unknown product '{id}'.");
        }
```

- [ ] **Step 4: catalog.json** — after the `"feed": [...]` array add:

```jsonc
  "cart": {
    "upsell": { "title": "tastier together", "productIds": ["classic-croissant", "syrniki-jam", "three-cheese-sandwich"] },
    "discount": { "title": "discounts and promotions", "text": "-50% on three croissants when you buy a drink", "tint": "#E7EFDC" },
    "photoOnReceipt": { "title": "photo on receipt", "text": "Take a pic, we will print it out and add it to your order as a gift", "cta": "Add photo" },
    "payment": { "addLabel": "Add card" }
  }
```

- [ ] **Step 5: Run all tests** → 33 pass. **Commit** `feat: cart checkout config in catalog (upsell, discount, photo, payment)`

---

### Task 2: CartPage rebuild — header, modifier lines, sections, payment chip

**Files:**
- Modify: `CartPage.xaml` (header block lines 26–34; pay bar chip lines 45–52; sections host after ItemsPanel)
- Modify: `CartPage.xaml.cs`
- Create: `CartPage.Sections.cs`
- Modify: `App.xaml.cs` (seed-mods hook)

**Interfaces:**
- Consumes: `Catalog.Data.{Store,CartConfig}`, `Catalog.Products/DisplayImage`, `Cart`, `Ui.Asset`, `Flow`.
- Produces: `private void BuildSections()` in the partial (called from `Rebuild()`).

- [ ] **Step 1: XAML header** — replace the header Grid content (keep back button):

```xml
    <!-- header: store + prep estimate -->
    <Grid Grid.Row="1" Padding="16,12,16,8" ColumnSpacing="12">
      <Grid.ColumnDefinitions>
        <ColumnDefinition Width="Auto" />
        <ColumnDefinition Width="*" />
      </Grid.ColumnDefinitions>
      <Border Grid.Column="0" Width="34" Height="34" CornerRadius="17" Background="#F1F4F9"
              VerticalAlignment="Center" Tapped="OnBackTapped">
        <TextBlock Text="←" Foreground="#1E1E1E" FontSize="15" HorizontalAlignment="Center" VerticalAlignment="Center" />
      </Border>
      <StackPanel Grid.Column="1" Spacing="1" VerticalAlignment="Center">
        <TextBlock x:Name="HeaderStoreText" Foreground="#1E1E1E" FontSize="15" FontWeight="SemiBold" />
        <TextBlock x:Name="HeaderPrepText" Foreground="#8A93A6" FontSize="12" />
      </StackPanel>
    </Grid>
```

- [ ] **Step 2: XAML sections host** — inside the ScrollViewer, after `ItemsPanel`:

```xml
      <StackPanel>
        <StackPanel x:Name="ItemsPanel" Spacing="10" Margin="0,0,0,12" />
        <StackPanel x:Name="SectionsPanel" Spacing="8" Margin="0,0,0,16" />
      </StackPanel>
```

(the ScrollViewer's direct child becomes this outer StackPanel).

- [ ] **Step 3: XAML payment chip** — replace the Mastercard chip Border with:

```xml
          <Border x:Name="PaymentChip" Height="48" CornerRadius="24" Background="White" HorizontalAlignment="Left"
                  VerticalAlignment="Center" Padding="14,0" Tapped="OnPaymentTapped">
            <StackPanel Orientation="Horizontal" Spacing="6" VerticalAlignment="Center">
              <TextBlock Text="💳" FontSize="15" VerticalAlignment="Center" />
              <TextBlock x:Name="PaymentLabelText" Foreground="#1E1E1E" FontSize="13" FontWeight="SemiBold" VerticalAlignment="Center" />
            </StackPanel>
          </Border>
```

- [ ] **Step 4: Code-behind** (`CartPage.xaml.cs`):

(a) In `Loaded`, before `Rebuild()`:

```csharp
            HeaderStoreText.Text = $"🐋 {Catalog.Data.Store.Name}";
            HeaderPrepText.Text = $"we'll prepare it in ~{Catalog.Data.Store.PrepMinutes} min";
            PaymentLabelText.Text = Catalog.Data.CartConfig?.Payment?.AddLabel ?? "";
            Ui.PressFeedback(PaymentChip);
```

(b) In `Rebuild()`, after the items loop add `BuildSections();` (sections stay visible for an empty cart too, like the real app).

(c) In `BuildRow`, after the size/price line add grouped modifier sub-lines:

```csharp
        foreach (var group in item.Modifiers.GroupBy(m => m))
        {
            mid.Children.Add(new TextBlock
            {
                Text = group.Count() > 1 ? $"+ {group.Key} ×{group.Count()}" : $"+ {group.Key}",
                FontSize = 11.5,
                Foreground = new SolidColorBrush(Color.FromArgb(255, 107, 121, 148)),
            });
        }
```

(d) Replace the row image construction with `Ui.Asset(item.Image)` (and the empty-string guard: `string.IsNullOrEmpty(item.Image) ? null : Ui.Asset(item.Image)`).

(e) Payment handler:

```csharp
    private void OnPaymentTapped(object sender, TappedRoutedEventArgs e)
        => Flow.Log(nameof(CartPage), "payment-method", "select", "add-card");
```

- [ ] **Step 5: Create `CartPage.Sections.cs`:**

```csharp
using DrinkItClone.Core;
using DrinkItClone.Services;
using Microsoft.UI;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Windows.UI;

namespace DrinkItClone.Presentation;

// Checkout sections below the item list: upsell, discounts, photo-on-receipt.
public sealed partial class CartPage
{
    private static readonly Color Ink = Color.FromArgb(255, 30, 30, 30);
    private static readonly Color CardBg = Color.FromArgb(255, 241, 244, 249);
    private static readonly Color DimText = Color.FromArgb(255, 138, 147, 166);

    private static Color Hex(string hex)
    {
        var v = hex.TrimStart('#');
        return Color.FromArgb(255, Convert.ToByte(v[..2], 16), Convert.ToByte(v[2..4], 16), Convert.ToByte(v[4..6], 16));
    }

    private void BuildSections()
    {
        SectionsPanel.Children.Clear();
        var cc = Catalog.Data.CartConfig;
        if (cc is null) return;
        if (cc.Upsell is { } upsell) AddSection(upsell.Title, BuildUpsellRow(upsell));
        if (cc.Discount is { } discount) AddSection(discount.Title, BuildDiscountCard(discount));
        if (cc.PhotoOnReceipt is { } photo) AddSection(photo.Title, BuildPhotoCard(photo));
    }

    private void AddSection(string title, UIElement body)
    {
        var panel = new StackPanel { Spacing = 10, Margin = new Thickness(0, 8, 0, 8) };
        panel.Children.Add(new TextBlock
        {
            Text = title, FontSize = 17, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold,
            Foreground = new SolidColorBrush(Ink),
        });
        panel.Children.Add(body);
        SectionsPanel.Children.Add(panel);
    }

    private UIElement BuildUpsellRow(CartUpsellDef upsell)
    {
        var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 10 };
        foreach (var id in upsell.ProductIds)
        {
            var p = Catalog.Products.First(x => x.Id == id);
            var panel = new StackPanel { Spacing = 5, Padding = new Thickness(10, 10, 10, 10) };
            var displayImage = Catalog.DisplayImage(p);
            panel.Children.Add(new Grid
            {
                Height = 72,
                Children =
                {
                    displayImage is null
                        ? new TextBlock { Text = "🥐", FontSize = 26, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center }
                        : new Image { Source = Ui.Asset(displayImage), Stretch = Stretch.Uniform },
                },
            });
            panel.Children.Add(new TextBlock
            {
                Text = p.Name, FontSize = 12, TextWrapping = TextWrapping.Wrap, MaxLines = 2, Height = 32,
                Foreground = new SolidColorBrush(Ink),
            });
            var bottom = new Grid();
            bottom.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            bottom.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            bottom.Children.Add(new TextBlock
            {
                Text = p.Sizes[0].Price.ToString("0.0"), FontSize = 12.5, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold,
                Foreground = new SolidColorBrush(Ink), VerticalAlignment = VerticalAlignment.Center,
            });
            var plus = new Border
            {
                Width = 26, Height = 26, CornerRadius = new CornerRadius(13), Background = new SolidColorBrush(Colors.White),
                Child = new TextBlock { Text = "+", FontSize = 14, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, Foreground = new SolidColorBrush(Ink) },
            };
            plus.Tapped += (_, e) =>
            {
                e.Handled = true;
                Cart.Add(p.Name, p.Sizes[0].Id == "STD" ? "—" : p.Sizes[0].Id, p.Sizes[0].Price, Catalog.DisplayImage(p) ?? "");
                Flow.Log(nameof(CartPage), $"upsell:{p.Id}", "add-to-cart", $"total={Cart.Total:0.0#}");
                Rebuild();
            };
            Ui.PressFeedback(plus);
            Grid.SetColumn(plus, 1);
            bottom.Children.Add(plus);
            panel.Children.Add(bottom);

            row.Children.Add(new Border { Width = 112, CornerRadius = new CornerRadius(16), Background = new SolidColorBrush(CardBg), Child = panel });
        }
        return new ScrollViewer
        {
            HorizontalScrollBarVisibility = ScrollBarVisibility.Hidden,
            HorizontalScrollMode = ScrollMode.Enabled,
            VerticalScrollMode = ScrollMode.Disabled,
            Content = row,
        };
    }

    private UIElement BuildDiscountCard(CartDiscountDef discount)
    {
        return new Border
        {
            CornerRadius = new CornerRadius(16), Padding = new Thickness(14, 12, 14, 12),
            Background = new SolidColorBrush(discount.Tint is null ? CardBg : Hex(discount.Tint)),
            Child = new TextBlock
            {
                Text = discount.Text, FontSize = 13, TextWrapping = TextWrapping.Wrap,
                Foreground = new SolidColorBrush(Ink),
            },
        };
    }

    private UIElement BuildPhotoCard(CartPhotoDef photo)
    {
        var grid = new Grid { ColumnSpacing = 12, Padding = new Thickness(12, 12, 12, 12) };
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.Children.Add(new Border
        {
            Width = 52, Height = 52, CornerRadius = new CornerRadius(14), Background = new SolidColorBrush(Colors.White),
            Child = new TextBlock { Text = "📸", FontSize = 22, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center },
        });
        var right = new StackPanel { Spacing = 4, VerticalAlignment = VerticalAlignment.Center };
        right.Children.Add(new TextBlock { Text = photo.Text, FontSize = 12.5, TextWrapping = TextWrapping.Wrap, Foreground = new SolidColorBrush(DimText) });
        var cta = new Border
        {
            Background = new SolidColorBrush(Colors.White), CornerRadius = new CornerRadius(14),
            Padding = new Thickness(14, 6, 14, 6), HorizontalAlignment = HorizontalAlignment.Left,
            Child = new TextBlock { Text = photo.Cta, FontSize = 12.5, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold, Foreground = new SolidColorBrush(Color.FromArgb(255, 31, 71, 215)) },
        };
        cta.Tapped += (_, _) => Flow.Log(nameof(CartPage), "photo-on-receipt", "add-photo");
        Ui.PressFeedback(cta);
        right.Children.Add(cta);
        Grid.SetColumn(right, 1);
        grid.Children.Add(right);
        return new Border { Background = new SolidColorBrush(CardBg), CornerRadius = new CornerRadius(16), Child = grid };
    }
}
```

(Note: the `Grid { Children = { ... } }` collection-initializer form isn't valid for conditionals — build that image host imperatively: create the Grid, then `host.Children.Add(...)`.)

- [ ] **Step 6: App seed hook** — in the `DRINKIT_SEED` block add after the two adds:

```csharp
            if (Environment.GetEnvironmentVariable("DRINKIT_SEED_MODS") == "1")
            {
                var mod = Services.Catalog.Modifier("vanilla");
                DrinkItClone.Core.Cart.Add($"{rasp.Name} (custom)", "M",
                    Services.Catalog.PriceOf(rasp, "M") + mod.Price,
                    Services.Catalog.DisplayImage(rasp) ?? "", [mod.Name]);
            }
```

- [ ] **Step 7: Build + capture**

`DRINKIT_ROUTE=CartPage DRINKIT_SEED=1 DRINKIT_SEED_MODS=1` → `docs/evidence/phase4-cart.png`; also `DRINKIT_SCROLL`-less second capture is fine (sections may need scrolling — capture once as-is; if sections are below the fold, relaunch with a taller seedless cart: `DRINKIT_ROUTE=CartPage` only → sections visible under the empty state).

Expected: header "🐋 West Hollywood / we'll prepare it in ~5 min"; custom raspberry row shows `+ Vanilla` sub-line; upsell row with 3 cards; discount card; photo card; pay bar with "💳 Add card" + 46.15 total + Pay.

- [ ] **Step 8: Commit** `feat: sectioned cart — prep header, modifier lines, upsell, discounts, photo, payment chip`

---

### Task 3: Exit gate

- [ ] Tests (33) + build 0 errors.
- [ ] Autowalk: green, `run complete`; cart add still `total=19.65`.
- [ ] Sweep (add `tastier|croissants|Take a pic|Add card|Add photo` to the grep terms): zero hits in app code.
- [ ] Captures: `phase4-cart.png` (+ empty-cart variant `phase4-cart-empty.png`) reviewed vs EN Cart frame section-for-section.
- [ ] PROGRESS.md `## Phase 4 — Cart & checkout (2026-07-12)`.
- [ ] Final commit `feat: Phase 4 complete — sectioned cart & checkout`.

---

## Self-Review Notes

- Spec §3.3 CartPage row coverage: store/prep header ✅, item rows with size/ml + modifier lines ✅ (ml shown via size label M/—; ml detail text is Phase 6 polish), upsell carousel adds in place ✅ (`Rebuild()` after add), discounts row ✅, photo-on-receipt ✅, payment selector (visual) ✅, Pay → OrderStatus unchanged ✅.
- Type consistency: `CartConfigDef` property names match JSON (`cart.upsell/discount/photoOnReceipt/payment` via camelCase; `CartConfig` via `JsonPropertyName("cart")`). `BuildSections` defined in partial, called from `Rebuild`.
- Payment stays visual-only (spec: simulated locally); Pay clears cart and navigates as today.
