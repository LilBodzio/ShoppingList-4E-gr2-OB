using ShoppingList.Models;

namespace ShoppingList.Views;

public partial class RecipesPage : ContentPage
{
    public RecipesPage()
    {
        InitializeComponent();
        BindingContext = new RecipesViewModel(MainViewModel.Shared);
    }
}