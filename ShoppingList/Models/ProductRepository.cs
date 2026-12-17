using System.Text.Json;

namespace ShoppingList.Models;

public class ProductRepository
{
    private readonly string _filePath = Path.Combine(FileSystem.AppDataDirectory, "products.json");

    public ProductList Load()
    {
        if (!File.Exists(_filePath))
            return new ProductList();

        try
        {
            return JsonSerializer.Deserialize<ProductList>(File.ReadAllText(_filePath)) ?? new ProductList();
        }
        catch (JsonException)
        {
            File.Copy(_filePath, _filePath + ".bak", true);
            return new ProductList();
        }
    }

    public void Save(ProductList productList)
    {
        var temporaryPath = _filePath + ".tmp";
        File.WriteAllText(temporaryPath, JsonSerializer.Serialize(productList));
        File.Move(temporaryPath, _filePath, true);
    }
}
