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
