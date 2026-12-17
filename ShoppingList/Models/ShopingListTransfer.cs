using System.Text.Json;
using Microsoft.Maui.Storage;

namespace ShoppingList.Models;

public class ShoppingListExport
{
    public string Format { get; set; } = ShoppingListTransfer.FormatName;
    public int Version { get; set; } = ShoppingListTransfer.CurrentVersion;
    public List<string> Categories { get; set; } = new();
    public List<Product> Products { get; set; } = new();
}

public static class ShoppingListTransfer
{
    public const string FormatName = "ShoppingList";
    public const int CurrentVersion = 1;

    private static readonly JsonSerializerOptions Options = new() { WriteIndented = true };

    public static async Task<string> WriteExportFileAsync(ProductList list)
    {
        var export = new ShoppingListExport
        {
            Categories = list.Categories,
            Products = list.Products
        };

        var path = Path.Combine(FileSystem.CacheDirectory, $"lista-zakupow-{DateTime.Now:yyyyMMdd-HHmm}.json");
        await File.WriteAllTextAsync(path, JsonSerializer.Serialize(export, Options));
        return path;
    }

    public static ShoppingListExport? Read(string json)
    {
        try
        {
            var export = JsonSerializer.Deserialize<ShoppingListExport>(json);

            if (export is null || export.Format != FormatName || export.Version > CurrentVersion)
                return null;

            export.Categories ??= new List<string>();
            export.Products ??= new List<Product>();
            return export;
        }
        catch (JsonException)
        {
            return null;
        }
    }
}