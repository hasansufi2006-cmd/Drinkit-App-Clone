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
