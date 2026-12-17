namespace ShoppingList.Models;

public class Product
{
    public string Name { get; set; } = string.Empty;
    public string Unit { get; set; } = "szt.";
    public string Category { get; set; } = "Inne";
    public decimal Quantity { get; set; } = 1;
    public bool IsPurchased { get; set; }
    public bool IsOptional { get; set; }
}