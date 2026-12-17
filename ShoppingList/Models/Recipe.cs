using System.Text.Json.Serialization;

namespace ShoppingList.Models;

public class Ingredient
{
    public string Name { get; set; } = string.Empty;
    public decimal Quantity { get; set; } = 1;
    public string Unit { get; set; } = "szt.";
    public string Category { get; set; } = ProductList.FallbackCategory;
    public bool IsOptional { get; set; }
}

public class Recipe
{
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public List<Ingredient> Ingredients { get; set; } = new();

    [JsonIgnore]
    public bool IsPredefined { get; set; }
}

public class RecipeBook
{
    public List<Recipe> Recipes { get; set; } = new();
}