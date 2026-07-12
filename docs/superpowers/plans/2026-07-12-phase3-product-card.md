# Phase 3 — Product Card + Customize Merge Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Make the product card the single product surface — per-product scene/tint chrome, an ingredients bottom sheet, a customize *state* (modifier grid + steppers) instead of the separate CustomizePage, food products without the M/L pill, and cart lines that carry size + modifiers.

**Architecture:** `ProductDef` gains `SceneTint`; the page derives all its chrome (background, bands) from scene-or-tint. `Cart` moves to `DrinkItClone.Core` (pure logic, xunit-testable, MAUI-portable) and `CartItem` gains `Modifiers`. `DrinkitProductPage` gets two visual states (info / customize) with a shared bottom bar showing the running total (base size + selected modifiers); the customize grid is ported from CustomizePage into a partial `DrinkitProductPage.Customize.cs`, then CustomizePage and its route are deleted. Asset-path construction is centralized in `Ui.Asset(...)` so the future MAUI/API image swap is one method.

**Tech Stack:** .NET 10, Uno.Sdk 6.5.36 Skia desktop, xunit. All Phase-1/2 conventions hold (capture harness, sweep rules, commit trailer).

**Repo root:** `C:\Users\Hasan\Downloads\Uno Platform Copy App - Claude`

## Global Constraints

- Spec Phase 3 exit: *"raspberry latte page matches ref screen-01 crop; sandwich page shows food-correct data; CustomizePage deleted."*
- No content literals in app code (Phase-1 rule). New exempt UI copy: `Ingredients` (sheet header — already exempt as chip label).
- Raspberry latte's rendered page must stay visually identical (its scene chrome — top gradient strip, warm bands — is keyed to `HasHeroScene`, not removed).
- Cart behavior invariants: seed totals stay 17.5 + 9.0 = 26.5; autowalk custom-add becomes a real customize-state add (17.5 + 2.15 vanilla = 19.65).
- Build/test/capture commands identical to Phase 2 plan (sleep 14; wincap 768×1680).
- Commits end with `Co-Authored-By: Claude Fable 5 <noreply@anthropic.com>`.

## File Structure

```
DrinkItClone/DrinkItClone.Core/Models.cs              (modify: ProductDef.SceneTint)
DrinkItClone/DrinkItClone.Core/Cart.cs                (create: moved from app + Modifiers support)
DrinkItClone/DrinkItClone.Core/Data/catalog.json      (modify: sceneTint per product)
DrinkItClone/DrinkItClone.Core.Tests/CartTests.cs     (create)
DrinkItClone/DrinkItClone.Core.Tests/EmbeddedCatalogTests.cs (modify: tint contract test)
DrinkItClone/DrinkItClone/Services/Cart.cs            (delete: moved to Core)
DrinkItClone/DrinkItClone/Services/Ui.cs              (modify: +Asset helper)
DrinkItClone/DrinkItClone/Presentation/DrinkitProductPage.xaml     (modify: named chrome, sheet + customize hosts, size pill x:Name)
DrinkItClone/DrinkItClone/Presentation/DrinkitProductPage.xaml.cs  (modify: tint chrome, running total, sheet, state switch)
DrinkItClone/DrinkItClone/Presentation/DrinkitProductPage.Customize.cs (create: ported grid)
DrinkItClone/DrinkItClone/Presentation/CustomizePage.xaml(.cs)     (delete)
DrinkItClone/DrinkItClone/App.xaml.cs                 (modify: route/ViewMap removal, autowalk)
DrinkItClone/DrinkItClone/Presentation/MenuPage.Feed.cs (modify: Ui.Asset usage)
DrinkItClone/DrinkItClone/Presentation/MenuPage.xaml.cs (modify: Ui.Asset usage)
```

---

### Task 1: Core — SceneTint + Cart move with modifiers (TDD)

**Files:**
- Modify: `DrinkItClone/DrinkItClone.Core/Models.cs` (ProductDef)
- Create: `DrinkItClone/DrinkItClone.Core/Cart.cs`
- Delete: `DrinkItClone/DrinkItClone/Services/Cart.cs`
- Modify: `DrinkItClone/DrinkItClone.Core/Data/catalog.json`
- Test: `DrinkItClone/DrinkItClone.Core.Tests/CartTests.cs`, `EmbeddedCatalogTests.cs`

**Interfaces:**
- Produces:

```csharp
// ProductDef gains:
public string? SceneTint { get; init; }   // hex page tint when no SceneImage

// DrinkItClone.Core.Cart (moved; same statics, new modifier support):
public sealed class CartItem
{
    public required string Name { get; init; }
    public required string Size { get; set; }
    public required decimal Price { get; set; }
    public required string Image { get; init; }
    public IReadOnlyList<string> Modifiers { get; init; } = [];
    public int Quantity { get; set; } = 1;
}
public static class Cart
{
    public static List<CartItem> Items { get; }
    public static event Action? Changed;
    public static decimal Total { get; }
    public static int Count { get; }
    public static void Add(string name, string size, decimal price, string image,
                           IReadOnlyList<string>? modifiers = null);   // merge key: name+size+modifier set
    public static void SetQuantity(CartItem item, int quantity);
    public static void Clear();
}
```

- App impact: every `using DrinkItClone.Services;` file that touches `Cart` also has (or gains) `using DrinkItClone.Core;` — MenuPage.xaml.cs, MenuPage.Feed.cs, DrinkitProductPage.xaml.cs, CartPage.xaml.cs, App.xaml.cs already import Core or get it added; CustomizePage still compiles until Task 4 deletes it.

- [ ] **Step 1: Failing tests**

`CartTests.cs`:

```csharp
using DrinkItClone.Core;
using Xunit;

namespace DrinkItClone.Core.Tests;

public class CartTests : IDisposable
{
    public CartTests() => Cart.Clear();
    public void Dispose() => Cart.Clear();

    [Fact]
    public void Add_SameNameSizeAndModifiers_MergesQuantity()
    {
        Cart.Add("Latte", "M", 10m, "x.png", ["vanilla"]);
        Cart.Add("Latte", "M", 10m, "x.png", ["vanilla"]);
        Assert.Single(Cart.Items);
        Assert.Equal(2, Cart.Items[0].Quantity);
        Assert.Equal(20m, Cart.Total);
    }

    [Fact]
    public void Add_DifferentModifiers_CreatesSeparateLines()
    {
        Cart.Add("Latte", "M", 10m, "x.png", ["vanilla"]);
        Cart.Add("Latte", "M", 12.15m, "x.png", ["vanilla", "caramel"]);
        Assert.Equal(2, Cart.Items.Count);
    }

    [Fact]
    public void Add_NoModifiers_DefaultsEmpty()
    {
        Cart.Add("Latte", "M", 10m, "x.png");
        Assert.Empty(Cart.Items[0].Modifiers);
    }

    [Fact]
    public void SetQuantity_Zero_RemovesLine()
    {
        Cart.Add("Latte", "M", 10m, "x.png");
        Cart.SetQuantity(Cart.Items[0], 0);
        Assert.Empty(Cart.Items);
    }
}
```

Append to `EmbeddedCatalogTests.cs`:

```csharp
    [Fact]
    public void Load_EveryProduct_HasSceneImageOrSceneTint()
    {
        var cat = EmbeddedCatalog.Load();
        foreach (var p in cat.Products)
            Assert.True(p.SceneImage is not null || p.SceneTint is not null,
                $"product '{p.Id}' needs sceneImage or sceneTint for its product page");
    }
```

- [ ] **Step 2: Run** → FAIL (`Cart` not in Core; `SceneTint` missing).

- [ ] **Step 3: Implement**

(a) `Models.cs` — in `ProductDef`, after `SceneImage`:

```csharp
    /// <summary>Hex page tint used for product-page chrome when there is no SceneImage.</summary>
    public string? SceneTint { get; init; }
```

(b) Create `DrinkItClone.Core/Cart.cs` — move the class from `Services/Cart.cs`, change namespace to `DrinkItClone.Core`, add `Modifiers` and the merge key:

```csharp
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
```

(c) Delete `DrinkItClone/DrinkItClone/Services/Cart.cs`.

(d) catalog.json — add `"sceneTint"` next to each product's `tileImage` line (raspberry keeps its scene and also gets a fallback tint):

| product | sceneTint |
|---|---|
| raspberry-latte | `#4E5930` |
| iced-latte | `#5B6470` |
| espresso-drinkit | `#3B2C24` |
| cheese-foam-latte | `#6B5D4F` |
| seeded-sandwich | `#4A5230` |
| syrniki-jam | `#6E4A3F` |
| matcha-latte-raspberry | `#46583C` |
| babyccino | `#7A6E5F` |
| tea-tonic-spiced-orange | `#7A4E2E` |
| drip-box-ethiopia | `#33261E` |
| classic-croissant | `#7A5C36` |
| three-cheese-sandwich | `#6B5636` |
| chicken-quinoa-bowl | `#4F5A45` |
| panini-ham-cheese | `#6D5842` |

(e) Fix app compile: `CustomizePage.xaml.cs`, `CartPage.xaml.cs` — add `using DrinkItClone.Core;` if missing (Cart moved namespaces; check each file that references `Cart`).

- [ ] **Step 4: Run tests** (30 expected: 25 + 4 cart + 1 tint) → PASS. Build the app → 0 errors.

- [ ] **Step 5: Commit** `feat: Cart in Core with modifier lines; per-product sceneTint`

---

### Task 2: Ui.Asset — one place builds image sources

**Files:**
- Modify: `DrinkItClone/DrinkItClone/Services/Ui.cs`
- Modify: `DrinkitProductPage.xaml.cs`, `MenuPage.xaml.cs`, `MenuPage.Feed.cs` (replace inline BitmapImage construction)

**Interfaces:**
- Produces: `public static Microsoft.UI.Xaml.Media.Imaging.BitmapImage? Asset(string? file)` on `DrinkItClone.Services.Ui` — returns null for null input. **This is the single seam for the future API-image swap (user note 2026-07-12: MAUI + image APIs later).**

- [ ] **Step 1: Add to Ui.cs**

```csharp
    /// <summary>
    /// Resolves a catalog image name to an ImageSource. Single seam for the planned
    /// swap from bundled assets to API-served images (keep all lookups going through here).
    /// </summary>
    public static Microsoft.UI.Xaml.Media.Imaging.BitmapImage? Asset(string? file)
        => file is null ? null : new Microsoft.UI.Xaml.Media.Imaging.BitmapImage(new Uri($"ms-appx:///Assets/{file}"));
```

- [ ] **Step 2: Replace usages**

In `DrinkitProductPage.xaml.cs`, `MenuPage.xaml.cs`, `MenuPage.Feed.cs`: every `new BitmapImage(new Uri($"ms-appx:///Assets/{X}"))` becomes `Ui.Asset(X)` (for non-null-checked spots, `Ui.Asset(X)!`). `MenuPage.Feed.cs`'s `AssetImage` helper keeps its shape but uses `Ui.Asset(file)` internally. Static `Source="ms-appx:///Assets/..."` in XAML (status-bar-free art like the map, barista, store photos) stays — those are page art, not catalog content.

- [ ] **Step 3: Build** → 0 errors. **Commit** `refactor: centralize catalog image resolution in Ui.Asset`

---

### Task 3: Product page — tint chrome, food size rules, running total, ingredients sheet

**Files:**
- Modify: `DrinkItClone/DrinkItClone/Presentation/DrinkitProductPage.xaml`
- Modify: `DrinkItClone/DrinkItClone/Presentation/DrinkitProductPage.xaml.cs`

**Interfaces:**
- Consumes: `Catalog.*`, `Cart.Add(..., modifiers)`, `Ui.Asset`.
- Produces (Task 4 relies on): fields `private readonly Dictionary<string, int> _modifiers = new();` (modifier id → qty), `private decimal RunningTotal { get; }` (= `Catalog.PriceOf(Current, _size)` + Σ modifier price×qty), method `private void RefreshPrice()` (updates `AddPriceText`), x:Names `SheetOverlay`, `SheetTitle`, `SheetBody`, `CustomizeHost`, `InfoBody` (the hero+modifier rows container), `SizePill`.

- [ ] **Step 1: XAML — name the chrome + add hosts**

(a) Root `Grid` (line 7): `Background="#4E5930"` → `x:Name="PageRoot"` keeping the attribute (code overrides per product). Page-level `Background="#1E2012"` stays (letterbox).

(b) Top gradient image (line 27): add `x:Name="TopGradient"`.

(c) The two `Rectangle` bands (rows 5 and 6): add `x:Name="ModifierBand"` and `x:Name="BottomBand"`.

(d) Size pill Border (row 6, the one with `Tapped="OnSizeLTapped"` wrapping M/L): add `x:Name="SizePill"`.

(e) Wrap nothing else; add two overlays as the LAST children of the root grid (so they cover all rows):

```xml
    <!-- customize state host (built in DrinkitProductPage.Customize.cs); covers hero+modifier rows -->
    <Grid x:Name="CustomizeHost" Grid.Row="2" Grid.RowSpan="4" Visibility="Collapsed" />

    <!-- ingredients bottom sheet -->
    <Grid x:Name="SheetOverlay" Grid.RowSpan="7" Background="#66000000" Visibility="Collapsed" Tapped="OnSheetDismiss">
      <Border Background="White" CornerRadius="24,24,0,0" VerticalAlignment="Bottom" Padding="22,18,22,34">
        <StackPanel Spacing="10">
          <Border Width="44" Height="4" CornerRadius="2" Background="#D9DEE7" HorizontalAlignment="Center" />
          <TextBlock Text="Ingredients" FontSize="18" FontWeight="SemiBold" Foreground="#1E1E1E" />
          <TextBlock x:Name="SheetBody" FontSize="14" TextWrapping="Wrap" Foreground="#5A6272" LineHeight="21" />
        </StackPanel>
      </Border>
    </Grid>
```

(The plan reserves `SheetTitle` but the header is fixed UI copy — no name needed; drop it.)

- [ ] **Step 2: Code-behind**

(a) Fields + running total:

```csharp
    private readonly Dictionary<string, int> _modifiers = new(); // modifier id -> qty

    private decimal RunningTotal =>
        Catalog.PriceOf(Current, _size) + _modifiers.Sum(kv => Catalog.Modifier(kv.Key).Price * kv.Value);

    private void RefreshPrice() => AddPriceText.Text = $"+  {RunningTotal:0.0#}";
```

Replace both `AddPriceText.Text = $"+  {Price:0.0}";` occurrences (in `ApplyProduct` and `SetSize`) with `RefreshPrice();`. The `Price` property stays (used by flow logs) but log strings switch to `RunningTotal`.

(b) `ApplyProduct()` additions — reset state and drive chrome from scene/tint (add `using Microsoft.UI.Xaml.Media;` already present):

```csharp
        _modifiers.Clear();
        CloseCustomize();           // defined in Task 4 partial; for this task add a stub: private void CloseCustomize() {}
        SheetOverlay.Visibility = Visibility.Collapsed;

        var scene = Catalog.HasHeroScene(Current);
        var tint = Current.SceneTint ?? "#4E5930";
        PageRoot.Background = new SolidColorBrush(ParseHex(tint));
        TopGradient.Visibility = scene ? Visibility.Visible : Visibility.Collapsed;
        ModifierBand.Visibility = scene ? Visibility.Visible : Visibility.Collapsed;
        BottomBand.Visibility = scene ? Visibility.Visible : Visibility.Collapsed;

        // food (or single-size drinks) hide the size selector; the add pill takes the full row
        SizePill.Visibility = Current.Kind == "food" ? Visibility.Collapsed : Visibility.Visible;
```

(c) Ingredients chip now opens the sheet (was: navigate to Customize):

```csharp
    private void OnIngredientsTapped(object sender, TappedRoutedEventArgs e)
    {
        SheetBody.Text = Current.Ingredients ?? "";
        SheetOverlay.Visibility = Visibility.Visible;
        Flow.Log(nameof(DrinkitProductPage), "ingredients-chip", "open-sheet");
    }

    private void OnSheetDismiss(object sender, TappedRoutedEventArgs e)
    {
        SheetOverlay.Visibility = Visibility.Collapsed;
        Flow.Log(nameof(DrinkitProductPage), "ingredients-sheet", "dismiss");
    }
```

(d) `OnAddTapped` carries modifiers:

```csharp
    private void OnAddTapped(object sender, TappedRoutedEventArgs e)
    {
        var modifierNames = _modifiers.SelectMany(kv => Enumerable.Repeat(Catalog.Modifier(kv.Key).Name, kv.Value)).ToList();
        var size = Current.Kind == "food" ? "—" : _size;
        Cart.Add(Current.Name, size, RunningTotal, Catalog.DisplayImage(Current) ?? "", modifierNames);
        Flow.Log(nameof(DrinkitProductPage), "add-pill", "add-to-cart",
            $"product={Current.Name} size={size} mods={_modifiers.Count} price={RunningTotal:0.0#} cartTotal={Cart.Total:0.0#}");
        Flow.Navigate(this, "add-pill", "CartPage");
    }
```

(e) Modifier carousel cards become tappable — in `BuildModifierCards`, after constructing each card Border:

```csharp
            var cardBorder = new Border { /* existing props */ };
            cardBorder.Tapped += (_, _) => OpenCustomize(id); // Task 4; stub for now: private void OpenCustomize(string? focusId = null) {}
            Ui.PressFeedback(cardBorder);
```

- [ ] **Step 3: Build + captures**

Raspberry (`DRINKIT_ROUTE=DrinkitProduct`) → must look identical to phase1-product.png (scene chrome intact, price `+  17.5`). Sandwich (`DRINKIT_PRODUCT=Sandwich`) → olive tint page, **no size pill**, add pill full-width `+  12.5`. Espresso (`DRINKIT_PRODUCT=Espresso`) → dark-brown tint page with M/L (60/90 ml). Save as `docs/evidence/phase3-product-{raspberry,sandwich,espresso}.png`.

- [ ] **Step 4: Commit** `feat: product page tint chrome, food size rules, ingredients sheet, modifier-aware total`

---

### Task 4: Customize state + delete CustomizePage

**Files:**
- Create: `DrinkItClone/DrinkItClone/Presentation/DrinkitProductPage.Customize.cs`
- Modify: `DrinkitProductPage.xaml.cs` (remove Task-3 stubs)
- Delete: `Presentation/CustomizePage.xaml`, `Presentation/CustomizePage.xaml.cs`
- Modify: `App.xaml.cs` (ViewMap + route + autowalk)

**Interfaces:**
- Consumes: Task 3's `_modifiers`, `RefreshPrice()`, `CustomizeHost`, `Current`.
- Produces: `private void OpenCustomize(string? focusId = null)`, `private void CloseCustomize()` (replace Task-3 stubs).

- [ ] **Step 1: Create the partial** (port of CustomizePage's grid, keyed to `_modifiers`, over a scrim):

```csharp
using DrinkItClone.Core;
using DrinkItClone.Services;
using Microsoft.UI;
using Microsoft.UI.Xaml.Media;
using Windows.UI;

namespace DrinkItClone.Presentation;

// Customize state: modifier grid + steppers rendered over the product scene.
public sealed partial class DrinkitProductPage
{
    private bool _customizeOpen;

    private void OpenCustomize(string? focusId = null)
    {
        if (Current.CustomizeIds.Count == 0)
        {
            Flow.Log(nameof(DrinkitProductPage), "customize", "no-options", $"product={Current.Id}");
            return;
        }
        if (focusId is not null && Current.CustomizeIds.Contains(focusId) && !_modifiers.ContainsKey(focusId))
        {
            _modifiers[focusId] = 1;
        }
        _customizeOpen = true;
        CustomizeHost.Visibility = Visibility.Visible;
        BuildCustomizeGrid();
        RefreshPrice();
        Flow.Log(nameof(DrinkitProductPage), "customize", "open", $"focus={focusId}");
    }

    private void CloseCustomize()
    {
        _customizeOpen = false;
        CustomizeHost.Visibility = Visibility.Collapsed;
        RefreshPrice();
    }

    private void BuildCustomizeGrid()
    {
        CustomizeHost.Children.Clear();
        // scrim + rounded panel with a close row and a 3-column grid of modifier cards
        var options = Current.CustomizeIds.Select(Catalog.Modifier).ToList();

        var grid = new Grid { RowSpacing = 10, ColumnSpacing = 10, Padding = new Thickness(14, 8, 14, 14) };
        for (var c = 0; c < 3; c++) grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        var rows = (options.Count + 2) / 3;
        for (var r = 0; r < rows; r++) grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

        for (var i = 0; i < options.Count; i++)
        {
            var card = BuildCustomizeCard(options[i], lastRow: i / 3 == (options.Count - 1) / 3);
            Grid.SetRow(card, i / 3);
            Grid.SetColumn(card, i % 3);
            grid.Children.Add(card);
        }

        var closeRow = new Grid { Padding = new Thickness(14, 10, 14, 0) };
        var back = new Border
        {
            Width = 38, Height = 38, CornerRadius = new CornerRadius(19),
            Background = new SolidColorBrush(Color.FromArgb(70, 255, 255, 255)),
            HorizontalAlignment = HorizontalAlignment.Left,
            Child = new TextBlock { Text = "←", FontSize = 15, Foreground = new SolidColorBrush(Colors.White), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center },
        };
        back.Tapped += (_, _) => { CloseCustomize(); Flow.Log(nameof(DrinkitProductPage), "customize", "close"); };
        Ui.PressFeedback(back);
        closeRow.Children.Add(back);

        var panel = new StackPanel { VerticalAlignment = VerticalAlignment.Bottom };
        panel.Children.Add(closeRow);
        panel.Children.Add(new ScrollViewer { Content = grid, MaxHeight = 560 });

        var scrim = new Border
        {
            Background = new SolidColorBrush(Color.FromArgb(120, 20, 16, 10)),
            Child = panel,
        };
        CustomizeHost.Children.Add(scrim);
    }

    private Border BuildCustomizeCard(ModifierDef ing, bool lastRow)
    {
        var selected = _modifiers.ContainsKey(ing.Id);
        var fg = new SolidColorBrush(selected ? Color.FromArgb(255, 30, 30, 30) : Colors.White);
        var fgDim = new SolidColorBrush(selected ? Color.FromArgb(150, 30, 30, 30) : Color.FromArgb(170, 255, 255, 255));

        var panel = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Spacing = 4 };
        if (ing.Icon is not null)
        {
            panel.Children.Add(new Border
            {
                Width = 48, Height = 48, CornerRadius = new CornerRadius(12), HorizontalAlignment = HorizontalAlignment.Center,
                Child = new Image { Source = Ui.Asset(ing.Icon), Stretch = Stretch.UniformToFill },
            });
        }
        else
        {
            panel.Children.Add(new TextBlock { Text = "+", FontSize = 24, TextAlignment = TextAlignment.Center, Foreground = fg });
        }
        panel.Children.Add(new TextBlock
        {
            Text = ing.Name, FontSize = 14, TextAlignment = TextAlignment.Center,
            TextWrapping = TextWrapping.Wrap, Foreground = fg, Margin = new Thickness(0, 4, 0, 0),
        });
        if (ing.Price > 0)
        {
            panel.Children.Add(new TextBlock { Text = $"+{ing.Price:0.0#}", FontSize = 11.5, TextAlignment = TextAlignment.Center, Foreground = fgDim });
        }

        if (selected)
        {
            var stepper = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 12, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 8, 0, 0) };
            var minus = MakeStepButton("−");
            minus.Tapped += (_, e) => { e.Handled = true; StepModifier(ing.Id, -1); };
            var plus = MakeStepButton("+");
            plus.Tapped += (_, e) => { e.Handled = true; StepModifier(ing.Id, +1); };
            stepper.Children.Add(minus);
            stepper.Children.Add(new TextBlock { Text = _modifiers[ing.Id].ToString(), FontSize = 15, VerticalAlignment = VerticalAlignment.Center, Foreground = fg });
            stepper.Children.Add(plus);
            panel.Children.Add(stepper);
        }
        else if (!lastRow)
        {
            panel.Children.Add(new TextBlock { Text = "+", FontSize = 17, TextAlignment = TextAlignment.Center, Foreground = fgDim, Margin = new Thickness(0, 10, 0, 0) });
        }

        var card = new Border
        {
            Height = lastRow ? 122 : 168, CornerRadius = new CornerRadius(20),
            Background = selected ? new SolidColorBrush(Colors.White) : new SolidColorBrush(Color.FromArgb(66, 255, 255, 255)),
            Child = panel,
        };
        card.Tapped += (_, _) => ToggleModifier(ing.Id);
        return card;
    }

    private static Border MakeStepButton(string glyph) => new()
    {
        Width = 36, Height = 36, CornerRadius = new CornerRadius(18),
        Background = new SolidColorBrush(Color.FromArgb(18, 0, 0, 0)),
        Child = new TextBlock { Text = glyph, FontSize = 16, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center },
    };

    private void ToggleModifier(string id)
    {
        if (!_modifiers.Remove(id)) _modifiers[id] = 1;
        Flow.Log(nameof(DrinkitProductPage), $"customize:{id}", "toggle",
            $"selected={_modifiers.ContainsKey(id)} price={RunningTotal:0.0#}");
        BuildCustomizeGrid();
        RefreshPrice();
    }

    private void StepModifier(string id, int delta)
    {
        var q = _modifiers.GetValueOrDefault(id) + delta;
        if (q <= 0) _modifiers.Remove(id);
        else _modifiers[id] = q;
        Flow.Log(nameof(DrinkitProductPage), $"customize-stepper:{id}", delta > 0 ? "increment" : "decrement",
            $"qty={q} price={RunningTotal:0.0#}");
        BuildCustomizeGrid();
        RefreshPrice();
    }
}
```

- [ ] **Step 2:** Remove the Task-3 stubs (`CloseCustomize`, `OpenCustomize`) from `DrinkitProductPage.xaml.cs`.

- [ ] **Step 3:** Delete `CustomizePage.xaml` + `.xaml.cs`. In `App.xaml.cs`: remove `new ViewMap<CustomizePage>(),` and `new ("Customize", View: views.FindByView<CustomizePage>()),`; autowalk: replace `await Go("Customize");` with a customize-state simulation comment-free equivalent — since autowalk drives routes only, change the walk to:

```csharp
        await Go("Menu");
        await Go("DrinkitProduct");
        var walkProduct = Services.Catalog.Products.First(p => p.Id == "raspberry-latte");
        var walkPrice = Services.Catalog.PriceOf(walkProduct, "M") + Services.Catalog.Modifier("vanilla").Price;
        DrinkItClone.Core.Cart.Add($"{walkProduct.Name} (custom)", "M", walkPrice,
            Services.Catalog.DisplayImage(walkProduct) ?? "", [Services.Catalog.Modifier("vanilla").Name]);
```

(keep the rest of the walk unchanged; `Services.Cart` references in App.xaml.cs become `DrinkItClone.Core.Cart` or just `Cart` with a using).

- [ ] **Step 4: Build + verify + captures**

Build → 0 errors (CustomizePage gone). Captures: raspberry product page, then we cannot tap in harness — verify customize via autowalk-free check: temporarily set `DRINKIT_CUSTOMIZE=1` env in `ApplyProduct`? **No — keep it simple:** add a harness hook next to DRINKIT_SCROLL's pattern, in `DrinkitProductPage` `OnNavigatedTo`:

```csharp
        if (Environment.GetEnvironmentVariable("DRINKIT_CUSTOMIZE") == "1")
        {
            _ = DispatcherQueue.TryEnqueue(async () => { await Task.Delay(1200); OpenCustomize("vanilla"); });
        }
```

Launch `DRINKIT_ROUTE=DrinkitProduct DRINKIT_CUSTOMIZE=1` → capture `phase3-customize-state.png`: modifier grid over the raspberry scene, Vanilla selected with stepper, price pill `+  19.65`.

- [ ] **Step 5: Commit** `feat: customize is a product-page state; CustomizePage removed`

---

### Task 5: Exit gate

**Files:** `PROGRESS.md`

- [ ] **Step 1:** Full tests (30) + app build 0 errors.
- [ ] **Step 2:** Autowalk (route list no longer contains Customize) → all navs OK, cart add `total=19.65`, `run complete`, no FAILED/EXCEPTION.
- [ ] **Step 3:** Literal sweep (Phase-1 command) → clean.
- [ ] **Step 4:** Captures: `phase3-product-raspberry.png` vs `phase1-product.png` (identical), sandwich (tint, no size pill), espresso (tint, M/L ml), `phase3-customize-state.png`.
- [ ] **Step 5:** PROGRESS.md `## Phase 3 — Product card + customize merge (2026-07-12)` + note the `Ui.Asset` seam for the MAUI/API-images future.
- [ ] **Step 6:** Final commit `feat: Phase 3 complete — single product surface with customize state`

---

## Self-Review Notes

- **Spec Phase 3 items**: per-product scene/tint ✅ (T1+T3), nutrition ✅ (P1), ingredients sheet ✅ (T3), product-aware modifiers ✅ (P1 + carousel tap→customize T3/T4), size logic by kind ✅ (T3), customize as state ✅ (T4), add-to-cart carries size+modifiers ✅ (T3 + Core Cart T1), CustomizePage deleted ✅ (T4).
- **Type consistency**: `_modifiers`/`RefreshPrice`/`RunningTotal` defined T3, consumed T4; `Cart.Add` 5-arg form defined T1, used T3/T4; `Ui.Asset` defined T2, used T4.
- **Deviation note**: spec's `sceneTint` example lived in the original JSON sketch — now implemented for all 14 products. `DRINKIT_CUSTOMIZE` joins the existing env-hook harness family (ROUTE/PRODUCT/SEED/SCROLL/AUTOWALK).
- **CartPage** renders `CartItem` fields that all still exist; modifier display in cart is Phase 4 by design.
