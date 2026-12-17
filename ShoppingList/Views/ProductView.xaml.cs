using ShoppingList.Models;

namespace ShoppingList.Views;

public partial class ProductView : ContentView
{
    public ProductView()
    {
        InitializeComponent();
    }

    private void OnQuantityUnfocused(object? sender, FocusEventArgs e)
    {
        (BindingContext as ProductViewModel)?.RefreshQuantityText();
    }
}