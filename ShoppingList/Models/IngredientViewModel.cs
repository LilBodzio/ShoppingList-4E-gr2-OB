using System.Globalization;
using System.Windows.Input;

namespace ShoppingList.Models;

public class IngredientViewModel : ObservableObject
{
    private bool _isSelected = true;

    public IngredientViewModel(Ingredient ingredient)
    {
        Ingredient = ingredient;
        RemoveCommand = new Command(() => RemoveRequested?.Invoke(this));
    }

    public event Action<IngredientViewModel>? RemoveRequested;

    public Ingredient Ingredient { get; }
    public string Name => Ingredient.Name;
    public bool IsOptional => Ingredient.IsOptional;
    public ICommand RemoveCommand { get; }

    public string DetailText =>
        $"{Ingredient.Quantity.ToString("0.###", CultureInfo.CurrentCulture)} {Ingredient.Unit} · {Ingredient.Category}";

    public bool IsSelected
    {
        get => _isSelected;
        set
        {
            if (_isSelected == value)
                return;

            _isSelected = value;
            OnPropertyChanged();
        }
    }
}