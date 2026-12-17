namespace ShoppingList.Models;

public class ProductList
{
    public const string FallbackCategory = "Inne";

    public static readonly string[] DefaultCategories =
    {
        "Nabiał", "Warzywa i owoce", "Pieczywo", "Mięso", "Napoje",
        "Chemia", "Elektronika", "AGD", FallbackCategory
    };

    public List<string> Categories { get; set; } = new();
    public List<Product> Products { get; set; } = new();

    public void Add(Product product) => Products.Add(product);

    public void Remove(Product product) => Products.Remove(product);

    public void MoveToEnd(Product product)
    {
        if (Products.Remove(product))
            Products.Add(product);
    }

    /// <summary>Returns the stored name of the category (case-insensitive match) or null if it does not exist.</summary>
    public string? FindCategory(string? name)
    {
        var trimmed = name?.Trim();

        if (string.IsNullOrEmpty(trimmed))
            return null;

        return Categories.FirstOrDefault(item => string.Equals(item, trimmed, StringComparison.OrdinalIgnoreCase));
    }

    public bool HasCategory(string? name) => FindCategory(name) is not null;

    /// <summary>Adds a new category. Returns false for an empty name or a category that already exists.</summary>
    public bool AddCategory(string name)
    {
        var trimmed = name.Trim();

        if (trimmed.Length == 0 || HasCategory(trimmed))
            return false;

        Categories.Add(trimmed);
        return true;
    }

    /// <summary>
    /// Seeds the predefined categories (first run or a file saved by an older version)
    /// and guarantees that every product points to an existing category.
    /// Returns true when anything was changed.
    /// </summary>
    public bool EnsureCategories()
    {
        var changed = false;

        if (Categories.Count == 0)
        {
            Categories.AddRange(DefaultCategories);
            changed = true;
        }

        foreach (var product in Products)
        {
            if (string.IsNullOrWhiteSpace(product.Category))
            {
                product.Category = FallbackCategory;
                changed = true;
            }

            var existing = FindCategory(product.Category);

            if (existing is null)
            {
                product.Category = product.Category.Trim();
                Categories.Add(product.Category);
                changed = true;
            }
            else if (existing != product.Category)
            {
                product.Category = existing;
                changed = true;
            }
        }

        return changed;
    }
}
