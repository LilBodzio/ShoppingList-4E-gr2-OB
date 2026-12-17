using System.Text.Json;

namespace ShoppingList.Models;

public class RecipeRepository
{
    private readonly string _filePath = Path.Combine(FileSystem.AppDataDirectory, "recipes.json");

    public RecipeBook Load()
    {
        if (!File.Exists(_filePath))
            return new RecipeBook();

        try
        {
            return JsonSerializer.Deserialize<RecipeBook>(File.ReadAllText(_filePath)) ?? new RecipeBook();
        }
        catch (JsonException)
        {
            File.Copy(_filePath, _filePath + ".bak", true);
            return new RecipeBook();
        }
    }

    public void Save(RecipeBook book)
    {
        var temporaryPath = _filePath + ".tmp";
        File.WriteAllText(temporaryPath, JsonSerializer.Serialize(book));
        File.Move(temporaryPath, _filePath, true);
    }
}