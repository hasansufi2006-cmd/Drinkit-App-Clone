# Phase 1 — JSON Asset Catalog + Data Foundation Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Move every piece of app content (products, prices, nutrition, modifiers, store info) out of XAML/C# into one JSON catalog, so the DrinkIt clone runs 100% from data while looking identical to today.

**Architecture:** A new plain class library `DrinkItClone.Core` holds the catalog models, a validating JSON parser, and the catalog file itself (embedded resource). An xunit project tests the parser against both synthetic JSON and the real catalog. The Uno app's existing static `Services.Catalog` becomes a thin adapter over `DrinkItClone.Core`, and the five pages that hardcode content are rewired to read from it.

**Tech Stack:** .NET 10, Uno.Sdk 6.5.36 (app), System.Text.Json (Core), xunit (tests). Central package management is ON (`Directory.Packages.props`).

**Repo root for all paths/commands:** `C:\Users\Hasan\Downloads\Uno Platform Copy App - Claude`

## Global Constraints

- Spec: [docs/superpowers/specs/2026-07-11-drinkit-v2-design.md](../specs/2026-07-11-drinkit-v2-design.md). Phase 1 exit: *"grep shows no product names/prices in XAML/C#; app runs identically from JSON."*
- **No content in code:** product names, prices, nutrition values, modifier names, store name/address/hours may not appear as literals in `.xaml` or app `.cs` files. Allowed literals: brand wordmark `drinkit`, fake status bar (`10:56`, `LTE`), UI copy (`Your order`, `Pay`, `Order here`, `Ready for pickup`, `Order is ready`, `Tips`, `Route`, `Ingredients`, `Cart · `, empty-state text), glyphs (`+`, `−`, `←`, `✕`, `⌄`, `♥`, emoji).
- Malformed catalog → **fail fast** at startup with a clear exception (spec §5). Missing image → tinted placeholder, never a crash (spec §5).
- Visuals must stay identical for the existing 6 products (same names, prices, images, seed cart 17.5 + 9.0 = 26.5). New catalog products may appear in the menu grid with placeholder tiles — that is expected, not a regression.
- Keep the existing static-service pattern (`Services.Catalog`, `Services.Cart`, `Services.Flow`) — no DI rework.
- PowerShell is denied in this environment — use bash/dotnet CLI only. Launch the app via the built exe directly, never `dotnet run`.
- Build command for the app: `dotnet build DrinkItClone/DrinkItClone/DrinkItClone.csproj -f net10.0-desktop --nologo -v q` (expect `0 Error(s)`).
- Every commit message ends with:
  `Co-Authored-By: Claude Fable 5 <noreply@anthropic.com>`

## File Structure

```
DrinkItClone/
  DrinkItClone.sln                      (modify: add 2 projects)
  Directory.Packages.props              (modify: add test package versions)
  DrinkItClone/                         (existing Uno app)
    DrinkItClone.csproj                 (modify: ProjectReference to Core)
    App.xaml.cs                         (modify: seed + autowalk from catalog)
    Services/Catalog.cs                 (rewrite: adapter over Core)
    Presentation/MenuPage.xaml          (modify: x:Name store text)
    Presentation/MenuPage.xaml.cs       (modify: categories/products from Core)
    Presentation/DrinkitProductPage.xaml     (modify: x:Name nutrition/modifiers)
    Presentation/DrinkitProductPage.xaml.cs  (modify: all content from catalog)
    Presentation/CustomizePage.xaml          (modify: x:Name nutrition)
    Presentation/CustomizePage.xaml.cs       (modify: ingredients from catalog)
    Presentation/StoresPage.xaml         (modify: x:Name store texts)
    Presentation/StoresPage.xaml.cs      (modify: set store texts)
    Presentation/OrderStatusPage.xaml    (modify: x:Name barista/points/store)
    Presentation/OrderStatusPage.xaml.cs (modify: set from catalog)
  DrinkItClone.Core/                    (NEW: plain net10.0 classlib)
    DrinkItClone.Core.csproj
    Models.cs                           (catalog records)
    CatalogParser.cs                    (parse + validate)
    EmbeddedCatalog.cs                  (load embedded JSON)
    Data/catalog.json                   (EmbeddedResource: ALL content)
  DrinkItClone.Core.Tests/              (NEW: xunit)
    DrinkItClone.Core.Tests.csproj
    CatalogParserTests.cs
    EmbeddedCatalogTests.cs
```

Design note: the spec (§3.1) placed the JSON at `App/Assets/data/catalog.json`; it lives in `Core/Data/catalog.json` as an EmbeddedResource instead so the parser tests exercise **the real shipped catalog** without touching the Uno asset pipeline. Same editability, one source of truth.

---

### Task 1: Git repository + baseline commit

**Files:** none created in-project (repo plumbing only; a `.gitignore` already exists at `DrinkItClone/.gitignore` but the repo root needs its own).

**Interfaces:** none — later tasks rely on `git commit` working from repo root.

- [ ] **Step 1: Initialize the repo at the project root**

```bash
cd "C:\Users\Hasan\Downloads\Uno Platform Copy App - Claude"
git init -b main
```

- [ ] **Step 2: Create root .gitignore**

Create `.gitignore` (repo root) with:

```gitignore
bin/
obj/
*.user
.vs/
*.log
```

- [ ] **Step 3: Baseline commit**

```bash
git add -A
git commit -m "chore: baseline v1.1 app before Phase 1 (JSON catalog)

Co-Authored-By: Claude Fable 5 <noreply@anthropic.com>"
```

Expected: commit succeeds; `git status` clean (evidence PNGs are committed on purpose — they are the project's fidelity record).

---

### Task 2: Core class library + test project scaffold

**Files:**
- Create: `DrinkItClone/DrinkItClone.Core/DrinkItClone.Core.csproj`
- Create: `DrinkItClone/DrinkItClone.Core.Tests/DrinkItClone.Core.Tests.csproj`
- Modify: `DrinkItClone/Directory.Packages.props`
- Modify: `DrinkItClone/DrinkItClone.sln` (via `dotnet sln add`)
- Modify: `DrinkItClone/DrinkItClone/DrinkItClone.csproj`

**Interfaces:**
- Produces: project `DrinkItClone.Core` (namespace `DrinkItClone.Core`, TFM `net10.0`) referenced by both the app and the tests.

- [ ] **Step 1: Create the Core project file**

Create `DrinkItClone/DrinkItClone.Core/DrinkItClone.Core.csproj`:

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <RootNamespace>DrinkItClone.Core</RootNamespace>
  </PropertyGroup>
  <ItemGroup>
    <EmbeddedResource Include="Data\catalog.json" />
  </ItemGroup>
</Project>
```

(`Directory.Build.props` gives it ImplicitUsings + Nullable automatically. The EmbeddedResource entry points at a file created in Task 4 — the project won't build until a placeholder exists, so also create `DrinkItClone/DrinkItClone.Core/Data/catalog.json` containing `{}` now.)

- [ ] **Step 2: Create the test project file**

Create `DrinkItClone/DrinkItClone.Core.Tests/DrinkItClone.Core.Tests.csproj`:

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <IsPackable>false</IsPackable>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="Microsoft.NET.Test.Sdk" />
    <PackageReference Include="xunit" />
    <PackageReference Include="xunit.runner.visualstudio" />
  </ItemGroup>
  <ItemGroup>
    <ProjectReference Include="..\DrinkItClone.Core\DrinkItClone.Core.csproj" />
  </ItemGroup>
</Project>
```

- [ ] **Step 3: Add package versions to central package management**

In `DrinkItClone/Directory.Packages.props`, inside the empty `<ItemGroup>`:

```xml
  <ItemGroup>
    <PackageVersion Include="Microsoft.NET.Test.Sdk" Version="17.12.0" />
    <PackageVersion Include="xunit" Version="2.9.2" />
    <PackageVersion Include="xunit.runner.visualstudio" Version="2.8.2" />
  </ItemGroup>
```

- [ ] **Step 4: Reference Core from the app**

In `DrinkItClone/DrinkItClone/DrinkItClone.csproj`, add before `</Project>`:

```xml
  <ItemGroup>
    <ProjectReference Include="..\DrinkItClone.Core\DrinkItClone.Core.csproj" />
  </ItemGroup>
```

- [ ] **Step 5: Add projects to the solution and build everything**

```bash
cd "C:\Users\Hasan\Downloads\Uno Platform Copy App - Claude\DrinkItClone"
dotnet sln add DrinkItClone.Core/DrinkItClone.Core.csproj DrinkItClone.Core.Tests/DrinkItClone.Core.Tests.csproj
dotnet build DrinkItClone.Core.Tests/DrinkItClone.Core.Tests.csproj --nologo -v q
dotnet build DrinkItClone/DrinkItClone.csproj -f net10.0-desktop --nologo -v q
```

Expected: both builds `0 Error(s)`. If the Uno `Directory.Build.props`/`.targets` interfere with the plain projects (unlikely — they only set ImplicitUsings/Nullable/NoWarn), report the exact error rather than improvising.

- [ ] **Step 6: Commit**

```bash
cd "C:\Users\Hasan\Downloads\Uno Platform Copy App - Claude"
git add -A && git commit -m "feat: scaffold DrinkItClone.Core classlib + xunit test project

Co-Authored-By: Claude Fable 5 <noreply@anthropic.com>"
```

---

### Task 3: Catalog models + validating parser (TDD)

**Files:**
- Create: `DrinkItClone/DrinkItClone.Core/Models.cs`
- Create: `DrinkItClone/DrinkItClone.Core/CatalogParser.cs`
- Test: `DrinkItClone/DrinkItClone.Core.Tests/CatalogParserTests.cs`

**Interfaces:**
- Produces (used by Tasks 4–8):

```csharp
namespace DrinkItClone.Core;

public sealed class SizeDef      { string Id; int? Ml; decimal Price; }
public sealed class NutritionDef { int? CaffeineMg; int Kcal; double ProteinG; double FatsG; double CarbsG; }
public sealed class ModifierDef  { string Id; string Name; decimal Price; string? Icon; }
public sealed class ProductDef   { string Id; string Name; string Kind; /* "drink" | "food" */
                                   IReadOnlyList<string> Categories; IReadOnlyList<SizeDef> Sizes;
                                   NutritionDef? Nutrition; string? Ingredients;
                                   string? TileImage; string? SceneImage;
                                   IReadOnlyList<string> ModifierIds; IReadOnlyList<string> CustomizeIds;
                                   bool Available /* default true */; IReadOnlyList<string> Badges; }
public sealed class StoreDef     { string Name; string Address; string OpenUntil; string Note; int PrepMinutes; }
public sealed class OrderStatusDef { string Barista; int Points; }
public sealed class CatalogData  { StoreDef Store; IReadOnlyList<string> Categories;
                                   IReadOnlyList<ModifierDef> Modifiers; IReadOnlyList<ProductDef> Products;
                                   OrderStatusDef OrderStatus; }
public sealed class CatalogFormatException : Exception;
public static class CatalogParser { public static CatalogData Parse(string json); }
```

All collection properties default to empty lists (never null); `Available` defaults to `true`.

- [ ] **Step 1: Write the failing tests**

Create `DrinkItClone/DrinkItClone.Core.Tests/CatalogParserTests.cs`:

```csharp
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
        var json = MinimalValid.Replace("\"categories\": [\"Coffee\"],\n          \"sizes\"", "\"categories\": [\"Tea\"],\n          \"sizes\"");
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
}
```

- [ ] **Step 2: Run tests to verify they fail**

```bash
cd "C:\Users\Hasan\Downloads\Uno Platform Copy App - Claude\DrinkItClone"
dotnet test DrinkItClone.Core.Tests/DrinkItClone.Core.Tests.csproj --nologo -v q
```

Expected: FAIL — compile errors: `CatalogParser` / `CatalogData` do not exist.

- [ ] **Step 3: Write the models**

Create `DrinkItClone/DrinkItClone.Core/Models.cs`:

```csharp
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

public sealed class CatalogData
{
    public StoreDef Store { get; init; } = new();
    public IReadOnlyList<string> Categories { get; init; } = [];
    public IReadOnlyList<ModifierDef> Modifiers { get; init; } = [];
    public IReadOnlyList<ProductDef> Products { get; init; } = [];
    public OrderStatusDef OrderStatus { get; init; } = new();
}

public sealed class CatalogFormatException(string message) : Exception(message);
```

- [ ] **Step 4: Write the parser**

Create `DrinkItClone/DrinkItClone.Core/CatalogParser.cs`:

```csharp
using System.Text.Json;

namespace DrinkItClone.Core;

public static class CatalogParser
{
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNameCaseInsensitive = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
    };

    public static CatalogData Parse(string json)
    {
        CatalogData? data;
        try
        {
            data = JsonSerializer.Deserialize<CatalogData>(json, Options);
        }
        catch (JsonException ex)
        {
            throw new CatalogFormatException($"Catalog is not valid JSON: {ex.Message}");
        }
        if (data is null) throw new CatalogFormatException("Catalog is not valid JSON: document was null.");

        var errors = new List<string>();

        if (string.IsNullOrWhiteSpace(data.Store.Name)) errors.Add("store.name is required.");
        if (data.Categories.Count == 0) errors.Add("categories must be non-empty.");
        if (data.Products.Count == 0) errors.Add("products must be non-empty.");

        var dupModifiers = data.Modifiers.GroupBy(m => m.Id).Where(g => g.Count() > 1).Select(g => g.Key);
        foreach (var id in dupModifiers) errors.Add($"duplicate modifier id '{id}'.");

        var dupProducts = data.Products.GroupBy(p => p.Id).Where(g => g.Count() > 1).Select(g => g.Key);
        foreach (var id in dupProducts) errors.Add($"duplicate product id '{id}'.");

        var modifierIds = data.Modifiers.Select(m => m.Id).ToHashSet();
        var categorySet = data.Categories.ToHashSet();

        foreach (var p in data.Products)
        {
            var label = $"product '{p.Id}'";
            if (string.IsNullOrWhiteSpace(p.Id)) errors.Add("a product is missing an id.");
            if (string.IsNullOrWhiteSpace(p.Name)) errors.Add($"{label}: name is required.");
            if (p.Kind is not ("drink" or "food")) errors.Add($"{label}: kind '{p.Kind}' must be 'drink' or 'food'.");
            if (p.Sizes.Count == 0) errors.Add($"{label}: at least one size is required.");
            foreach (var s in p.Sizes)
            {
                if (s.Price <= 0) errors.Add($"{label}: size '{s.Id}' price must be > 0.");
                if (p.Kind == "drink" && s.Ml is null or <= 0) errors.Add($"{label}: drink size '{s.Id}' must specify ml.");
            }
            foreach (var c in p.Categories.Where(c => !categorySet.Contains(c)))
                errors.Add($"{label}: unknown category '{c}'.");
            foreach (var m in p.ModifierIds.Concat(p.CustomizeIds).Where(m => !modifierIds.Contains(m)))
                errors.Add($"{label}: unknown modifier reference '{m}'.");
        }

        if (errors.Count > 0)
            throw new CatalogFormatException("Catalog validation failed:\n- " + string.Join("\n- ", errors));

        return data;
    }
}
```

- [ ] **Step 5: Run tests to verify they pass**

```bash
dotnet test DrinkItClone.Core.Tests/DrinkItClone.Core.Tests.csproj --nologo -v q
```

Expected: PASS (9 tests).

- [ ] **Step 6: Commit**

```bash
cd "C:\Users\Hasan\Downloads\Uno Platform Copy App - Claude"
git add -A && git commit -m "feat: catalog models + validating JSON parser with tests

Co-Authored-By: Claude Fable 5 <noreply@anthropic.com>"
```

---

### Task 4: Author the full EN catalog + embedded loader (TDD)

**Files:**
- Create (replace `{}` placeholder): `DrinkItClone/DrinkItClone.Core/Data/catalog.json`
- Create: `DrinkItClone/DrinkItClone.Core/EmbeddedCatalog.cs`
- Test: `DrinkItClone/DrinkItClone.Core.Tests/EmbeddedCatalogTests.cs`

**Interfaces:**
- Produces: `EmbeddedCatalog.Load()` → validated `CatalogData`; `EmbeddedCatalog.ReadJson()` → raw string.
- Content contract used by Tasks 5–8: product ids `raspberry-latte`, `iced-latte`, `espresso-drinkit`, `cheese-foam-latte`, `seeded-sandwich`, `syrniki-jam` exist with today's names/prices/images; modifier ids `raspberry-topping`, `cheese-foam`, `espresso-drinkit-shot`, `healthy-all-in-one` (product-card row) and `raspberry`, `vanilla`, `coconut`, `chestnut`, `pistachio`, `caramel`, `toppings`, `vanilla-syrup`, `gingerbread` (customize grid) exist.

- [ ] **Step 1: Write the failing tests**

Create `DrinkItClone/DrinkItClone.Core.Tests/EmbeddedCatalogTests.cs`:

```csharp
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
}
```

- [ ] **Step 2: Run tests to verify they fail**

```bash
dotnet test DrinkItClone.Core.Tests/DrinkItClone.Core.Tests.csproj --nologo -v q
```

Expected: FAIL — `EmbeddedCatalog` does not exist.

- [ ] **Step 3: Write the loader**

Create `DrinkItClone/DrinkItClone.Core/EmbeddedCatalog.cs`:

```csharp
using System.Reflection;

namespace DrinkItClone.Core;

public static class EmbeddedCatalog
{
    private const string ResourceName = "DrinkItClone.Core.Data.catalog.json";

    public static string ReadJson()
    {
        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(ResourceName)
            ?? throw new CatalogFormatException($"Embedded catalog '{ResourceName}' not found.");
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }

    public static CatalogData Load() => CatalogParser.Parse(ReadJson());
}
```

- [ ] **Step 4: Author the catalog**

Replace `DrinkItClone/DrinkItClone.Core/Data/catalog.json` with the full content below. Existing 6 products keep today's exact names/prices/images; 8 new products come from the Figma showcase EN row (prices scaled to the app's existing currency scale; no image assets yet → `tileImage: null` renders the placeholder from Task 5).

```jsonc
{
  "store": {
    "name": "West Hollywood",
    "address": "8424 Santa Monica Blvd, Suite C",
    "openUntil": "22:00",
    "note": "Suite C, ground floor. Free entrance",
    "prepMinutes": 5
  },
  "categories": ["Coffee", "Not coffee", "Food", "Desserts"],
  "modifiers": [
    { "id": "raspberry-topping",    "name": "Raspberry topping", "price": 0.5,  "icon": "drinkit_ic_raspberry.png" },
    { "id": "cheese-foam",          "name": "Cheese foam",       "price": 0.6,  "icon": "drinkit_ic_cheesefoam.png" },
    { "id": "espresso-drinkit-shot","name": "Espresso Drinkit",  "price": 0.8,  "icon": "drinkit_ic_espresso.png" },
    { "id": "healthy-all-in-one",   "name": "Healthy all in one","price": 0,    "icon": null },
    { "id": "raspberry",            "name": "Raspberry",         "price": 0.15, "icon": "drinkit_ic_raspberry.png" },
    { "id": "vanilla",              "name": "Vanilla",           "price": 2.15, "icon": "drinkit_ic_vanilla.png" },
    { "id": "coconut",              "name": "Coconut",           "price": 2.15, "icon": "drinkit_ic_coconut.png" },
    { "id": "chestnut",             "name": "Chestnut",          "price": 2.15, "icon": "drinkit_ic_chestnut.png" },
    { "id": "pistachio",            "name": "Pistachio",         "price": 2.15, "icon": "drinkit_ic_pistachio.png" },
    { "id": "caramel",              "name": "Caramel",           "price": 2.15, "icon": "drinkit_ic_caramel.png" },
    { "id": "toppings",             "name": "Toppings",          "price": 0,    "icon": null },
    { "id": "vanilla-syrup",        "name": "Vanilla Syrup",     "price": 0.15, "icon": "drinkit_ic_vanillasyrup.png" },
    { "id": "gingerbread",          "name": "Gingerbread",       "price": 0.15, "icon": null }
  ],
  "products": [
    {
      "id": "raspberry-latte", "name": "Raspberry Latte with Cheese Foam", "kind": "drink",
      "categories": ["Coffee"],
      "sizes": [ { "id": "M", "ml": 350, "price": 17.5 }, { "id": "L", "ml": 450, "price": 21.0 } ],
      "nutrition": { "caffeineMg": 100, "kcal": 395, "proteinG": 11.1, "fatsG": 27.4, "carbsG": 22.7 },
      "ingredients": "milk, espresso, raspberry puree, cheese foam",
      "tileImage": "drinkit_hero.png", "sceneImage": "drinkit_hero.png",
      "modifierIds": ["raspberry-topping", "cheese-foam", "espresso-drinkit-shot", "healthy-all-in-one"],
      "customizeIds": ["raspberry", "vanilla", "coconut", "chestnut", "pistachio", "caramel", "toppings", "vanilla-syrup", "gingerbread"]
    },
    {
      "id": "iced-latte", "name": "Iced Latte", "kind": "drink",
      "categories": ["Coffee"],
      "sizes": [ { "id": "M", "ml": 350, "price": 14.0 }, { "id": "L", "ml": 450, "price": 16.5 } ],
      "nutrition": { "caffeineMg": 120, "kcal": 180, "proteinG": 8.2, "fatsG": 9.5, "carbsG": 14.0 },
      "ingredients": "milk, espresso, ice",
      "tileImage": "drinkit_food_latte.png",
      "modifierIds": ["raspberry-topping", "cheese-foam", "espresso-drinkit-shot", "healthy-all-in-one"],
      "customizeIds": ["raspberry", "vanilla", "coconut", "chestnut", "pistachio", "caramel", "toppings", "vanilla-syrup", "gingerbread"]
    },
    {
      "id": "espresso-drinkit", "name": "Espresso Drinkit", "kind": "drink",
      "categories": ["Coffee"],
      "sizes": [ { "id": "M", "ml": 60, "price": 8.0 }, { "id": "L", "ml": 90, "price": 9.5 } ],
      "nutrition": { "caffeineMg": 180, "kcal": 25, "proteinG": 1.5, "fatsG": 0.5, "carbsG": 3.0 },
      "ingredients": "double espresso",
      "tileImage": "drinkit_ic_espresso.png",
      "modifierIds": ["healthy-all-in-one"],
      "customizeIds": ["vanilla", "caramel", "vanilla-syrup"]
    },
    {
      "id": "cheese-foam-latte", "name": "Cheese Foam Latte", "kind": "drink",
      "categories": ["Coffee"],
      "sizes": [ { "id": "M", "ml": 350, "price": 16.0 }, { "id": "L", "ml": 450, "price": 19.0 } ],
      "nutrition": { "caffeineMg": 110, "kcal": 320, "proteinG": 9.8, "fatsG": 18.2, "carbsG": 26.4 },
      "ingredients": "milk, espresso, cheese foam",
      "tileImage": "drinkit_ic_cheesefoam.png",
      "modifierIds": ["raspberry-topping", "espresso-drinkit-shot", "healthy-all-in-one"],
      "customizeIds": ["raspberry", "vanilla", "coconut", "chestnut", "pistachio", "caramel", "toppings", "vanilla-syrup", "gingerbread"]
    },
    {
      "id": "seeded-sandwich", "name": "Seeded Sandwich", "kind": "food",
      "categories": ["Food"],
      "sizes": [ { "id": "STD", "price": 12.5 } ],
      "nutrition": { "kcal": 420, "proteinG": 18.5, "fatsG": 22.0, "carbsG": 38.0 },
      "ingredients": "seeded bread, cream cheese, berry jam, cured meat",
      "tileImage": "drinkit_food_sandwich.png",
      "modifierIds": [],
      "customizeIds": []
    },
    {
      "id": "syrniki-jam", "name": "Syrniki with Jam", "kind": "food",
      "categories": ["Desserts"],
      "sizes": [ { "id": "STD", "price": 9.0 } ],
      "nutrition": { "kcal": 350, "proteinG": 16.0, "fatsG": 14.5, "carbsG": 39.0 },
      "ingredients": "cottage cheese, flour, strawberry jam",
      "tileImage": "drinkit_food_syrniki.png",
      "modifierIds": [],
      "customizeIds": []
    },
    {
      "id": "matcha-latte-raspberry", "name": "Matcha Latte with Raspberry", "kind": "drink",
      "categories": ["Not coffee"],
      "sizes": [ { "id": "M", "ml": 350, "price": 15.5 }, { "id": "L", "ml": 450, "price": 18.5 } ],
      "nutrition": { "caffeineMg": 60, "kcal": 280, "proteinG": 9.0, "fatsG": 12.5, "carbsG": 31.0 },
      "ingredients": "milk, matcha, raspberry puree",
      "tileImage": null,
      "modifierIds": ["raspberry-topping", "healthy-all-in-one"],
      "customizeIds": ["raspberry", "vanilla", "coconut", "toppings", "vanilla-syrup"],
      "badges": ["new"]
    },
    {
      "id": "babyccino", "name": "Babyccino", "kind": "drink",
      "categories": ["Not coffee"],
      "sizes": [ { "id": "M", "ml": 200, "price": 6.0 } ],
      "nutrition": { "kcal": 90, "proteinG": 4.5, "fatsG": 5.0, "carbsG": 7.5 },
      "ingredients": "steamed milk, marshmallows",
      "tileImage": null,
      "modifierIds": [],
      "customizeIds": [],
      "available": false
    },
    {
      "id": "tea-tonic-spiced-orange", "name": "Spiced Orange Tea-Tonic", "kind": "drink",
      "categories": ["Not coffee"],
      "sizes": [ { "id": "M", "ml": 350, "price": 14.5 }, { "id": "L", "ml": 450, "price": 17.0 } ],
      "nutrition": { "caffeineMg": 40, "kcal": 120, "proteinG": 0.5, "fatsG": 0.0, "carbsG": 29.0 },
      "ingredients": "black tea, tonic, orange, spices",
      "tileImage": null,
      "modifierIds": ["healthy-all-in-one"],
      "customizeIds": ["vanilla-syrup", "gingerbread"],
      "badges": ["new"]
    },
    {
      "id": "drip-box-ethiopia", "name": "Drip-Box Ethiopia Chelchele", "kind": "drink",
      "categories": ["Coffee"],
      "sizes": [ { "id": "M", "ml": 250, "price": 20.5 } ],
      "nutrition": { "caffeineMg": 210, "kcal": 5, "proteinG": 0.5, "fatsG": 0.0, "carbsG": 1.0 },
      "ingredients": "single-origin filter coffee",
      "tileImage": null,
      "modifierIds": [],
      "customizeIds": []
    },
    {
      "id": "classic-croissant", "name": "Classic Croissant", "kind": "food",
      "categories": ["Desserts"],
      "sizes": [ { "id": "STD", "price": 8.5 } ],
      "nutrition": { "kcal": 310, "proteinG": 6.5, "fatsG": 17.0, "carbsG": 32.5 },
      "ingredients": "butter croissant",
      "tileImage": null,
      "modifierIds": [],
      "customizeIds": []
    },
    {
      "id": "three-cheese-sandwich", "name": "Three Cheese Sandwich with Pastrami", "kind": "food",
      "categories": ["Food"],
      "sizes": [ { "id": "STD", "price": 14.0 } ],
      "nutrition": { "kcal": 450, "proteinG": 21.0, "fatsG": 24.0, "carbsG": 36.0 },
      "ingredients": "three cheeses, pastrami, grain bread",
      "tileImage": null,
      "modifierIds": [],
      "customizeIds": []
    },
    {
      "id": "chicken-quinoa-bowl", "name": "Bowl with Chicken, Quinoa, and Miso Paste", "kind": "food",
      "categories": ["Food"],
      "sizes": [ { "id": "STD", "price": 14.5 } ],
      "nutrition": { "kcal": 395, "proteinG": 24.0, "fatsG": 14.5, "carbsG": 41.0 },
      "ingredients": "chicken, quinoa, miso paste, vegetables",
      "tileImage": null,
      "modifierIds": [],
      "customizeIds": [],
      "badges": ["new"]
    },
    {
      "id": "panini-ham-cheese", "name": "Panini with Ham and Cheese", "kind": "food",
      "categories": ["Food"],
      "sizes": [ { "id": "STD", "price": 15.0 } ],
      "nutrition": { "kcal": 410, "proteinG": 19.0, "fatsG": 18.5, "carbsG": 40.5 },
      "ingredients": "ham, cheese, panini bread",
      "tileImage": null,
      "modifierIds": [],
      "customizeIds": [],
      "badges": ["new"]
    }
  ],
  "orderStatus": { "barista": "Barista Maria", "points": 120 }
}
```

(Write it as plain `.json` — the parser allows comments but don't rely on it.)

- [ ] **Step 5: Run all Core tests**

```bash
dotnet test DrinkItClone.Core.Tests/DrinkItClone.Core.Tests.csproj --nologo -v q
```

Expected: PASS (15 tests). If a validation error fires, the message names the offending product — fix the JSON, not the validator.

- [ ] **Step 6: Commit**

```bash
cd "C:\Users\Hasan\Downloads\Uno Platform Copy App - Claude"
git add -A && git commit -m "feat: full EN catalog.json (14 products) + embedded loader with tests

Co-Authored-By: Claude Fable 5 <noreply@anthropic.com>"
```

---

### Task 5: Catalog adapter + MenuPage rewire

**Files:**
- Rewrite: `DrinkItClone/DrinkItClone/Services/Catalog.cs`
- Modify: `DrinkItClone/DrinkItClone/Presentation/MenuPage.xaml` (line 38: `West Hollywood` → x:Name)
- Modify: `DrinkItClone/DrinkItClone/Presentation/MenuPage.xaml.cs`

**Interfaces:**
- Consumes: `DrinkItClone.Core.EmbeddedCatalog.Load()`, `CatalogData`, `ProductDef`, `ModifierDef`.
- Produces (used by Tasks 6–8):

```csharp
namespace DrinkItClone.Services;
public static class Catalog
{
    public static CatalogData Data { get; }                       // loaded once, fail-fast
    public static IReadOnlyList<ProductDef> Products { get; }
    public static IReadOnlyList<string> Categories { get; }
    public static ProductDef Selected { get; set; }               // defaults to first product
    public static ModifierDef Modifier(string id);
    public static decimal PriceOf(ProductDef p, string sizeLabel); // "M"→Sizes[0], "L"→Sizes[1] or last
    public static SizeDef SizeOf(ProductDef p, string sizeLabel);
    public static bool HasHeroScene(ProductDef p);                 // SceneImage != null
    public static string? DisplayImage(ProductDef p);              // SceneImage ?? TileImage
}
```

- [ ] **Step 1: Rewrite the adapter**

Replace the whole content of `DrinkItClone/DrinkItClone/Services/Catalog.cs`:

```csharp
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
```

- [ ] **Step 2: MenuPage.xaml — name the store text**

Line 38 (`<TextBlock Text="West Hollywood" Foreground="#1E1E1E" FontSize="13" />`) becomes:

```xml
          <TextBlock x:Name="StoreNameText" Foreground="#1E1E1E" FontSize="13" />
```

- [ ] **Step 3: MenuPage.xaml.cs — bind store name, categories, products from catalog**

Three changes:

(a) In the `Loaded` handler, before `BuildChips();` add:

```csharp
            StoreNameText.Text = Catalog.Data.Store.Name;
```

(b) In `BuildGrid()`, the filter line becomes:

```csharp
        var items = Catalog.Products.Where(p => p.Categories.Contains(_category)).ToList();
```

(c) Replace `BuildCard` with a version that reads catalog fields and tolerates missing images (`using DrinkItClone.Core;` added to the file's usings):

```csharp
    private Border BuildCard(ProductDef p)
    {
        var displayImage = Catalog.DisplayImage(p);
        var imageHost = new Border
        {
            CornerRadius = new CornerRadius(20, 20, 0, 0), Height = 130,
            Background = displayImage is null
                ? new SolidColorBrush(Color.FromArgb(255, 226, 232, 242))
                : null,
            Child = displayImage is null
                ? new TextBlock
                {
                    Text = "☕", FontSize = 34,
                    HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
                }
                : new Image
                {
                    Source = new BitmapImage(new Uri($"ms-appx:///Assets/{displayImage}")),
                    Stretch = Catalog.HasHeroScene(p) ? Stretch.UniformToFill : Stretch.Uniform,
                    Margin = Catalog.HasHeroScene(p) ? new Thickness(0) : new Thickness(16),
                },
        };
        var info = new StackPanel { Padding = new Thickness(12, 10, 12, 12), Spacing = 6 };
        info.Children.Add(new TextBlock
        {
            Text = p.Name, FontSize = 14, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold,
            Foreground = new SolidColorBrush(Color.FromArgb(255, 30, 30, 30)), TextWrapping = TextWrapping.Wrap,
        });
        info.Children.Add(new Border
        {
            Background = new SolidColorBrush(Colors.White), CornerRadius = new CornerRadius(14),
            Padding = new Thickness(10, 5, 10, 5), HorizontalAlignment = HorizontalAlignment.Left,
            Child = new TextBlock
            {
                Text = p.Sizes[0].Price.ToString("0.0"), FontSize = 13,
                FontWeight = Microsoft.UI.Text.FontWeights.SemiBold,
                Foreground = new SolidColorBrush(Color.FromArgb(255, 31, 71, 215)),
            },
        });

        var stack = new StackPanel();
        stack.Children.Add(imageHost);
        stack.Children.Add(info);

        var card = new Border
        {
            Background = new SolidColorBrush(Color.FromArgb(255, 241, 244, 249)),
            CornerRadius = new CornerRadius(20), Child = stack,
            Opacity = p.Available ? 1.0 : 0.45,
        };
        card.Tapped += (_, _) =>
        {
            if (!p.Available)
            {
                Flow.Log(nameof(MenuPage), $"product:{p.Id}", "blocked", "unavailable");
                return;
            }
            Catalog.Selected = p;
            Flow.Navigate(this, $"product:{p.Id}", "DrinkitProduct", $"price={p.Sizes[0].Price:0.0}");
        };
        Ui.PressFeedback(card);
        return card;
    }
```

- [ ] **Step 4: Build + run + capture**

```bash
cd "C:\Users\Hasan\Downloads\Uno Platform Copy App - Claude"
taskkill //IM DrinkItClone.exe //F 2>/dev/null
dotnet build DrinkItClone/DrinkItClone/DrinkItClone.csproj -f net10.0-desktop --nologo -v q
(DRINKIT_SEED=1 "./DrinkItClone/DrinkItClone/bin/Debug/net10.0-desktop/DrinkItClone.exe" &)
sleep 10
tools/WinCap/bin/Release/net10.0-windows/wincap.exe DrinkItClone docs/evidence/phase1-menu.png
taskkill //IM DrinkItClone.exe //F
```

Expected: build `0 Error(s)`. View `docs/evidence/phase1-menu.png` (Read tool): Coffee chip active with 5 products (4 with images identical to before + Drip-Box with placeholder tile ☕); cart pill `Cart · 2  26.5`. Tap-through not required here (autowalk covers it in Task 9).

- [ ] **Step 5: Commit**

```bash
git add -A && git commit -m "feat: Catalog adapter over Core + MenuPage runs from JSON catalog

Co-Authored-By: Claude Fable 5 <noreply@anthropic.com>"
```

---

### Task 6: DrinkitProductPage rewire (nutrition, modifiers, sizes from catalog)

**Files:**
- Modify: `DrinkItClone/DrinkItClone/Presentation/DrinkitProductPage.xaml` (nutrition row lines 102–122, modifier cards lines 130–158)
- Modify: `DrinkItClone/DrinkItClone/Presentation/DrinkitProductPage.xaml.cs`

**Interfaces:**
- Consumes: `Services.Catalog` (Task 5 surface), `ProductDef`, `ModifierDef`.

- [ ] **Step 1: XAML — name the nutrition value TextBlocks**

In the nutrition row (5 columns), replace each hardcoded value with a named TextBlock, keeping every other attribute exactly as-is. The 5 value/label pairs become:

```xml
        <TextBlock x:Name="NutCaffeine" Foreground="White" FontSize="14" HorizontalAlignment="Center" />
        <TextBlock Text="caffeine" Foreground="#96FFFFFF" FontSize="11" HorizontalAlignment="Center" />
        <!-- ... -->
        <TextBlock x:Name="NutKcal" Foreground="White" FontSize="14" HorizontalAlignment="Center" />
        <TextBlock Text="energy" Foreground="#96FFFFFF" FontSize="11" HorizontalAlignment="Center" />
        <!-- ... -->
        <TextBlock x:Name="NutProtein" Foreground="White" FontSize="14" HorizontalAlignment="Center" />
        <TextBlock Text="protein" Foreground="#96FFFFFF" FontSize="11" HorizontalAlignment="Center" />
        <!-- ... -->
        <TextBlock x:Name="NutFats" Foreground="White" FontSize="14" HorizontalAlignment="Center" />
        <TextBlock Text="fats" Foreground="#96FFFFFF" FontSize="11" HorizontalAlignment="Center" />
        <!-- ... -->
        <TextBlock x:Name="NutCarbs" Foreground="White" FontSize="14" HorizontalAlignment="Center" />
        <TextBlock Text="carbs" Foreground="#96FFFFFF" FontSize="11" HorizontalAlignment="Center" />
```

(`caffeine`/`energy`/`protein`/`fats`/`carbs` labels are UI copy and stay in XAML.)

- [ ] **Step 2: XAML — replace the 4 hardcoded modifier cards with a host panel**

The horizontal panel containing the 4 modifier Borders (lines ~130–158, the ones with `Raspberry topping`, `Cheese foam`, `Espresso Drinkit`, `Healthy all in one`) collapses to an empty named host with the same layout attributes as the current container:

```xml
      <StackPanel x:Name="ModifierCards" Orientation="Horizontal" Spacing="10" />
```

Keep the container's existing margins/positioning wrapper exactly as it is in the current XAML (only the four child Borders and their inner content are removed). Copy the Border attribute values (width/height/corner radius/background) from one of the removed cards into Step 3's code so the rendered cards keep today's exact geometry — read the current XAML before deleting and note: card `Width`, `Height`, `CornerRadius`, `Background`, icon size, text `FontSize=12.5`, `LineHeight=15`.

- [ ] **Step 3: Code-behind — apply product data**

In `DrinkitProductPage.xaml.cs` (add `using DrinkItClone.Core;`):

(a) Price/type plumbing at the top of the class becomes:

```csharp
    private ProductDef Current => Catalog.Selected;
    private decimal Price => Catalog.PriceOf(Current, _size);
```

(b) `ApplyProduct()` becomes:

```csharp
    private void ApplyProduct()
    {
        TitleText.Text = Current.Name;
        var image = Catalog.DisplayImage(Current);
        HeroImage.Source = image is null ? null
            : new Microsoft.UI.Xaml.Media.Imaging.BitmapImage(new Uri($"ms-appx:///Assets/{image}"));
        var scene = Catalog.HasHeroScene(Current);
        HeroImage.Stretch = scene ? Stretch.UniformToFill : Stretch.Uniform;
        HeroImage.MaxHeight = scene ? double.PositiveInfinity : 260;
        HeroImage.Margin = scene ? new Thickness(0) : new Thickness(48, 24, 48, 24);
        HeroImage.VerticalAlignment = scene ? VerticalAlignment.Stretch : VerticalAlignment.Center;

        var n = Current.Nutrition;
        NutCaffeine.Text = n?.CaffeineMg is int mg ? $"{mg} mg" : "—";
        NutKcal.Text = n is null ? "—" : $"{n.Kcal} kcal";
        NutProtein.Text = n is null ? "—" : $"{n.ProteinG:0.0} g";
        NutFats.Text = n is null ? "—" : $"{n.FatsG:0.0} g";
        NutCarbs.Text = n is null ? "—" : $"{n.CarbsG:0.0} g";

        BuildModifierCards();

        _size = "M";
        SizeMLabel.Text = "M";
        SizeMSub.Text = FormatMl(Catalog.SizeOf(Current, "M"));
        SizeLLabel.Text = "L";
        AddPriceText.Text = $"+  {Price:0.0}";
    }

    private static string FormatMl(SizeDef s) => s.Ml is int ml ? $"{ml} ml" : "";

    private void BuildModifierCards()
    {
        ModifierCards.Children.Clear();
        foreach (var id in Current.ModifierIds)
        {
            var m = Catalog.Modifier(id);
            var panel = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Spacing = 6 };
            if (m.Icon is not null)
            {
                panel.Children.Add(new Image
                {
                    Source = new Microsoft.UI.Xaml.Media.Imaging.BitmapImage(new Uri($"ms-appx:///Assets/{m.Icon}")),
                    Width = 44, Height = 44, Stretch = Stretch.Uniform,
                });
            }
            else
            {
                panel.Children.Add(new TextBlock { Text = "+", FontSize = 24, TextAlignment = TextAlignment.Center, Foreground = new SolidColorBrush(Colors.White) });
            }
            panel.Children.Add(new TextBlock
            {
                Text = m.Name, Foreground = new SolidColorBrush(Colors.White), FontSize = 12.5,
                TextAlignment = TextAlignment.Center, TextWrapping = TextWrapping.Wrap, LineHeight = 15,
            });
            ModifierCards.Children.Add(new Border
            {
                // geometry copied from the removed XAML cards (see Task 6 Step 2 note)
                Width = 96, Height = 118, CornerRadius = new CornerRadius(18),
                Background = new SolidColorBrush(Color.FromArgb(66, 120, 60, 60)),
                Padding = new Thickness(6),
                Child = panel,
            });
        }
    }
```

**Important:** the `Width/Height/CornerRadius/Background` values above are placeholders for whatever the current XAML cards actually use — copy the real values from the XAML you removed in Step 2 (they are visible in the pre-edit file). Also add `using Windows.UI;` and `using Microsoft.UI;` if not present (for `Color`/`Colors`).

(c) `OnAddTapped` becomes:

```csharp
    private void OnAddTapped(object sender, TappedRoutedEventArgs e)
    {
        Cart.Add(Current.Name, _size, Price, Catalog.DisplayImage(Current) ?? "");
        Flow.Log(nameof(DrinkitProductPage), "add-pill", "add-to-cart",
            $"product={Current.Name} size={_size} price={Price:0.0} cartTotal={Cart.Total:0.0#}");
        Flow.Navigate(this, "add-pill", "CartPage");
    }
```

(d) In `SetSize`, `SizeMSub.Text = size == "M" ? "350 ml" : "450 ml";` becomes:

```csharp
        SizeMSub.Text = FormatMl(Catalog.SizeOf(Current, size));
```

- [ ] **Step 4: Build + capture the raspberry product page**

```bash
cd "C:\Users\Hasan\Downloads\Uno Platform Copy App - Claude"
taskkill //IM DrinkItClone.exe //F 2>/dev/null
dotnet build DrinkItClone/DrinkItClone/DrinkItClone.csproj -f net10.0-desktop --nologo -v q
(DRINKIT_ROUTE=DrinkitProduct DRINKIT_SEED=1 "./DrinkItClone/DrinkItClone/bin/Debug/net10.0-desktop/DrinkItClone.exe" &)
sleep 10
tools/WinCap/bin/Release/net10.0-windows/wincap.exe DrinkItClone docs/evidence/phase1-product.png
taskkill //IM DrinkItClone.exe //F
```

Expected: view the PNG — visually identical to `docs/evidence/live-DrinkitProduct.png` (same nutrition numbers — now from JSON; same 3 modifier cards + `+ Healthy all in one`; same `M 350 ml / L` pill and `+  17.5`). Then also spot-check a food product:

```bash
taskkill //IM DrinkItClone.exe //F 2>/dev/null
(DRINKIT_ROUTE=DrinkitProduct DRINKIT_PRODUCT=Sandwich "./DrinkItClone/DrinkItClone/bin/Debug/net10.0-desktop/DrinkItClone.exe" &)
sleep 10
tools/WinCap/bin/Release/net10.0-windows/wincap.exe DrinkItClone docs/evidence/phase1-product-sandwich.png
taskkill //IM DrinkItClone.exe //F
```

Expected: sandwich page now shows `—` for caffeine and its own kcal/protein/fats/carbs from JSON, and **no modifier cards** (empty list in catalog) — a deliberate content improvement over the hardcoded 395-kcal raspberry data it showed before.

- [ ] **Step 5: Commit**

```bash
git add -A && git commit -m "feat: product page nutrition/modifiers/sizes from JSON catalog

Co-Authored-By: Claude Fable 5 <noreply@anthropic.com>"
```

---

### Task 7: CustomizePage rewire (ingredients + base price from catalog)

**Files:**
- Modify: `DrinkItClone/DrinkItClone/Presentation/CustomizePage.xaml` (nutrition block lines 40–57, same x:Name treatment as Task 6)
- Modify: `DrinkItClone/DrinkItClone/Presentation/CustomizePage.xaml.cs`

**Interfaces:**
- Consumes: `Services.Catalog.Selected`, `Catalog.Modifier(id)`, `Catalog.PriceOf`, `ModifierDef`.

- [ ] **Step 1: XAML — name the nutrition values**

Apply the same replacement as Task 6 Step 1 to CustomizePage.xaml lines 40–57: values become `x:Name="NutCaffeine"`, `NutKcal`, `NutProtein`, `NutFats`, `NutCarbs` (labels stay literal). Also line 88 `350 ml` gets `x:Name="SizeMSub"` (keep other attributes), and line 97's `Text="+ 17.5"` is removed (set from code on load).

- [ ] **Step 2: Code-behind — ingredients from catalog**

In `CustomizePage.xaml.cs` (add `using DrinkItClone.Core;`):

(a) Delete the `private sealed record Ingredient(...)` line, the `Ingredients` array, and `BasePrice`. Replace with:

```csharp
    private IReadOnlyList<ModifierDef> Options => Catalog.Selected.CustomizeIds.Select(Catalog.Modifier).ToList();
    private decimal BasePrice => Catalog.PriceOf(Catalog.Selected, "M");
```

(b) `_selection` init: keep keyed by modifier **id** and preselect vanilla only when the product offers it:

```csharp
    private readonly Dictionary<string, int> _selection = new();
```

and in the constructor before `BuildGrid()` runs (inside `Loaded`):

```csharp
            if (Catalog.Selected.CustomizeIds.Contains("vanilla") && _selection.Count == 0)
            {
                _selection["vanilla"] = 1;
            }
            NutCaffeine.Text = Catalog.Selected.Nutrition?.CaffeineMg is int mg ? $"{mg} mg" : "—";
            NutKcal.Text = Catalog.Selected.Nutrition is { } n1 ? $"{n1.Kcal} kcal" : "—";
            NutProtein.Text = Catalog.Selected.Nutrition is { } n2 ? $"{n2.ProteinG:0.0} g" : "—";
            NutFats.Text = Catalog.Selected.Nutrition is { } n3 ? $"{n3.FatsG:0.0} g" : "—";
            NutCarbs.Text = Catalog.Selected.Nutrition is { } n4 ? $"{n4.CarbsG:0.0} g" : "—";
            SizeMSub.Text = Catalog.SizeOf(Catalog.Selected, "M").Ml is int ml ? $"{ml} ml" : "";
```

(c) `CurrentPrice` becomes:

```csharp
    private decimal CurrentPrice =>
        BasePrice + _selection.Sum(kv => Catalog.Modifier(kv.Key).Price * kv.Value);
```

(d) `BuildGrid()` iterates `Options` (a local `var options = Options;` at the top, `options.Count`, `options[i]`) with the same 3-column layout math; `BuildCard(ModifierDef ing, bool lastRow)` uses `ing.Id` as the `_selection` key and `ing.Name`/`ing.Price`/`ing.Icon` for display (same rendering as today, including the `+{price:0.0#}` sub-label when `Price > 0` and the "+" placeholder when `Icon` is null). `Toggle(string id)` / `Step(string id, int delta)` keep their logic, keyed by id, with `Catalog.Modifier(id).Name` in flow-log messages.

(e) `OnAddTapped` becomes:

```csharp
    private void OnAddTapped(object sender, TappedRoutedEventArgs e)
    {
        var p = Catalog.Selected;
        Cart.Add($"{p.Name} (custom)", "M", CurrentPrice, Catalog.DisplayImage(p) ?? "");
        Flow.Log(nameof(CustomizePage), "add-pill", "add-to-cart", $"price={CurrentPrice:0.0#} cartTotal={Cart.Total:0.0#}");
        Flow.Navigate(this, "add-pill", "CartPage");
    }
```

- [ ] **Step 3: Build + capture**

```bash
cd "C:\Users\Hasan\Downloads\Uno Platform Copy App - Claude"
taskkill //IM DrinkItClone.exe //F 2>/dev/null
dotnet build DrinkItClone/DrinkItClone/DrinkItClone.csproj -f net10.0-desktop --nologo -v q
(DRINKIT_ROUTE=Customize "./DrinkItClone/DrinkItClone/bin/Debug/net10.0-desktop/DrinkItClone.exe" &)
sleep 10
tools/WinCap/bin/Release/net10.0-windows/wincap.exe DrinkItClone docs/evidence/phase1-customize.png
taskkill //IM DrinkItClone.exe //F
```

Expected: visually identical to the pre-change Customize page (9 cards, Vanilla selected with stepper, price pill `+ 19.65` = 17.5 + 2.15).

- [ ] **Step 4: Commit**

```bash
git add -A && git commit -m "feat: customize page ingredients and pricing from JSON catalog

Co-Authored-By: Claude Fable 5 <noreply@anthropic.com>"
```

---

### Task 8: App seed/autowalk + Stores/OrderStatus store content from catalog

**Files:**
- Modify: `DrinkItClone/DrinkItClone/App.xaml.cs` (seed lines 103–107, autowalk cart-add line ~204, DRINKIT_PRODUCT match line ~97)
- Modify: `DrinkItClone/DrinkItClone/Presentation/StoresPage.xaml` (lines 53, 54, 60, 71: add x:Names)
- Modify: `DrinkItClone/DrinkItClone/Presentation/StoresPage.xaml.cs`
- Modify: `DrinkItClone/DrinkItClone/Presentation/OrderStatusPage.xaml` (lines 41, 49, 78: add x:Names)
- Modify: `DrinkItClone/DrinkItClone/Presentation/OrderStatusPage.xaml.cs`

**Interfaces:**
- Consumes: `Services.Catalog` surface from Task 5.

- [ ] **Step 1: App.xaml.cs — seed and autowalk from catalog**

(a) `DRINKIT_PRODUCT` match keeps matching by name (`p.Name.Contains(...)`) — unchanged, it reads from the new `Products` automatically.

(b) Seed block (currently two literal `Cart.Add(...)` calls) becomes:

```csharp
        if (Environment.GetEnvironmentVariable("DRINKIT_SEED") == "1")
        {
            var rasp = Services.Catalog.Products.First(p => p.Id == "raspberry-latte");
            var syrniki = Services.Catalog.Products.First(p => p.Id == "syrniki-jam");
            Services.Cart.Add(rasp.Name, "M", Services.Catalog.PriceOf(rasp, "M"), Services.Catalog.DisplayImage(rasp) ?? "");
            Services.Cart.Add(syrniki.Name, "—", Services.Catalog.PriceOf(syrniki, "M"), Services.Catalog.DisplayImage(syrniki) ?? "");
        }
```

(c) Autowalk cart-add (currently `Services.Cart.Add("Raspberry Latte (custom)", "M", 19.65m, "drinkit_hero.png");`) becomes:

```csharp
        var walkProduct = Services.Catalog.Products.First(p => p.Id == "raspberry-latte");
        var walkPrice = Services.Catalog.PriceOf(walkProduct, "M") + Services.Catalog.Modifier("vanilla").Price;
        Services.Cart.Add($"{walkProduct.Name} (custom)", "M", walkPrice, Services.Catalog.DisplayImage(walkProduct) ?? "");
```

- [ ] **Step 2: StoresPage from catalog**

XAML: line 53 → `x:Name="StoreNameText"` (drop `Text`), line 54 → `x:Name="StoreAddressText"`, line 60 → `x:Name="StoreHoursText"`, line 71 → `x:Name="StoreNoteText"` (keep all other attributes).

Code-behind: in the existing `Loaded` handler (or constructor `Loaded += ...` if none), add:

```csharp
            StoreNameText.Text = Catalog.Data.Store.Name;
            StoreAddressText.Text = Catalog.Data.Store.Address;
            StoreHoursText.Text = $"till {Catalog.Data.Store.OpenUntil}";
            StoreNoteText.Text = Catalog.Data.Store.Note;
```

(with `using DrinkItClone.Services;` already present in that file).

- [ ] **Step 3: OrderStatusPage from catalog**

XAML: line 41 (`🐋 West Hollywood`) → `x:Name="StatusStoreText"`, line 49 (`120`) → `x:Name="PointsText"`, line 78 (`Barista Maria`) → `x:Name="BaristaText"` (keep all other attributes, drop the `Text` values).

Code-behind `Loaded` handler additions:

```csharp
            StatusStoreText.Text = $"🐋 {Catalog.Data.Store.Name}";
            PointsText.Text = Catalog.Data.OrderStatus.Points.ToString();
            BaristaText.Text = Catalog.Data.OrderStatus.Barista;
```

- [ ] **Step 4: Build + capture both pages**

```bash
cd "C:\Users\Hasan\Downloads\Uno Platform Copy App - Claude"
taskkill //IM DrinkItClone.exe //F 2>/dev/null
dotnet build DrinkItClone/DrinkItClone/DrinkItClone.csproj -f net10.0-desktop --nologo -v q
for R in Stores OrderStatus; do
  taskkill //IM DrinkItClone.exe //F 2>/dev/null
  (DRINKIT_ROUTE=$R "./DrinkItClone/DrinkItClone/bin/Debug/net10.0-desktop/DrinkItClone.exe" &)
  sleep 10
  tools/WinCap/bin/Release/net10.0-windows/wincap.exe DrinkItClone "docs/evidence/phase1-$R.png"
done
taskkill //IM DrinkItClone.exe //F
```

Expected: both PNGs visually identical to `live-Stores.png` / `live-OrderStatus.png`.

- [ ] **Step 5: Commit**

```bash
git add -A && git commit -m "feat: app seed, autowalk, stores + order-status content from catalog

Co-Authored-By: Claude Fable 5 <noreply@anthropic.com>"
```

---

### Task 9: Exit gate — content-literal sweep, autowalk regression, docs

**Files:**
- Modify: `PROGRESS.md` (new session entry)
- Possibly modify: any file the sweep flags

**Interfaces:** none — this is the phase gate.

- [ ] **Step 1: Content-literal sweep**

```bash
cd "C:\Users\Hasan\Downloads\Uno Platform Copy App - Claude\DrinkItClone\DrinkItClone"
grep -rEn "Raspberry|Syrniki|Sandwich|Latte|Espresso|Croissant|Babyccino|Matcha|Panini|Quinoa|West Hollywood|Santa Monica|Barista Maria|17\.5|19\.65|395 kcal|100 mg" \
  --include="*.xaml" --include="*.cs" Presentation Services App.xaml.cs Styles 2>/dev/null | grep -v obj
```

Expected: **zero hits** outside comments. (`raspberry-latte`/`syrniki-jam`/`vanilla` *ids* in App.xaml.cs and MenuPage/CustomizePage are allowed — ids are wiring, not content; the grep above deliberately uses capitalized display-name forms so ids don't match.) Any hit = fix it (move to catalog or x:Name + code-set), rerun until clean.

- [ ] **Step 2: Full test suite + autowalk regression**

```bash
cd "C:\Users\Hasan\Downloads\Uno Platform Copy App - Claude\DrinkItClone"
dotnet test DrinkItClone.Core.Tests/DrinkItClone.Core.Tests.csproj --nologo -v q
cd ..
taskkill //IM DrinkItClone.exe //F 2>/dev/null
rm -f "$TEMP/drinkit-flow.log"
(DRINKIT_AUTOWALK=1 "./DrinkItClone/DrinkItClone/bin/Debug/net10.0-desktop/DrinkItClone.exe" &)
sleep 30
grep autowalk "$TEMP/drinkit-flow.log"
taskkill //IM DrinkItClone.exe //F
```

Expected: tests PASS; autowalk log shows every `nav OK`, `cart add total=36.65` (17.5 + 9.0 seedless — actually autowalk runs without seed: total=19.65), and final `run complete`. Verify **no `FAILED`/`EXCEPTION` lines**.

- [ ] **Step 3: Fresh full-route captures**

```bash
cd "C:\Users\Hasan\Downloads\Uno Platform Copy App - Claude"
for R in Menu DrinkitProduct Customize CartPage OrderStatus Stores Refer; do
  taskkill //IM DrinkItClone.exe //F 2>/dev/null
  (DRINKIT_ROUTE=$R DRINKIT_SEED=1 "./DrinkItClone/DrinkItClone/bin/Debug/net10.0-desktop/DrinkItClone.exe" &)
  sleep 10
  tools/WinCap/bin/Release/net10.0-windows/wincap.exe DrinkItClone "docs/evidence/phase1-final-$R.png"
done
taskkill //IM DrinkItClone.exe //F
```

View each capture and compare against the corresponding `live-*.png`: identical except (a) new placeholder-tile products in menu/food categories, (b) per-product nutrition on non-raspberry product pages, (c) sandwich/syrniki product pages show no modifier cards. Those three diffs are the intended content improvements; anything else is a regression to fix.

- [ ] **Step 4: Update PROGRESS.md**

Add a `## Phase 1 — JSON catalog (2026-07-11)` section above the v2-planning entry summarizing: Core lib + parser + 15 tests, catalog.json with 14 products, all five content surfaces rewired, exit-gate grep clean, autowalk green, captures list.

- [ ] **Step 5: Final commit**

```bash
git add -A && git commit -m "feat: Phase 1 complete — app content fully driven by JSON catalog

Co-Authored-By: Claude Fable 5 <noreply@anthropic.com>"
```

---

## Self-Review Notes

- **Spec coverage:** §3.1 JSON schema → Tasks 3–4 (fields `hero`, `promos`, `loyalty`, `feed`, `cartUpsell`, `user` from the spec schema are **deliberately deferred to Phase 2** — they have no consumer until the feed exists; adding them now would be untestable dead data. The parser ignores unknown JSON members by default, so adding them later is non-breaking). §3.2 fail-fast → Task 3 parser + static-initializer load. §3.3 Phase-1 rewires → Tasks 5–8. Spec §5 missing-image placeholder → Task 5. Exit criteria → Task 9.
- **Type consistency:** `Catalog.PriceOf/SizeOf/DisplayImage/HasHeroScene/Modifier` defined in Task 5, consumed in 6–8 with matching signatures. `ProductDef` fields used by pages all exist in Task 3 models.
- **Known accepted diffs from "identical":** listed in Task 9 Step 3; all are content corrections the user already approved via the spec (per-product data).
- **Autowalk total in Task 9 Step 2:** autowalk adds raspberry M (17.5) + vanilla (2.15) = 19.65 with no seed items; the log line reads `total=19.65`.
