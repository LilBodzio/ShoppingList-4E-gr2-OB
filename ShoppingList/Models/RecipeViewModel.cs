using System.Windows.Input;

namespace ShoppingList.Models;

public class RecipeViewModel : ObservableObject
{
    private bool _isExpanded;

    public RecipeViewModel(Recipe recipe)
    {
        Recipe = recipe;
        Ingredients = recipe.Ingredients.Select(item => new IngredientViewModel(item)).ToList();
        ToggleCommand = new Command(() => IsExpanded = !IsExpanded);
        AddToListCommand = new Command(() => AddRequested?.Invoke(this));
        DeleteCommand = new Command(() => DeleteRequested?.Invoke(this));
    }

    public event Action<RecipeViewModel>? AddRequested;
    public event Action<RecipeViewModel>? DeleteRequested;

    public Recipe Recipe { get; }
    public IReadOnlyList<IngredientViewModel> Ingredients { get; }
    public string Name => Recipe.Name;
    public string Description => Recipe.Description;
    public bool HasDescription => !string.IsNullOrWhiteSpace(Recipe.Description);
    public bool CanDelete => !Recipe.IsPredefined;
    public string KindText => Recipe.IsPredefined ? "wbudowany" : "własny";
    public string CountText => $"{Ingredients.Count} skł.";
    public string ArrowText => IsExpanded ? "▼" : "▶";
    public ICommand ToggleCommand { get; }
    public ICommand AddToListCommand { get; }
    public ICommand DeleteCommand { get; }

    public bool IsExpanded
    {
        get => _isExpanded;
        set
        {
            if (_isExpanded == value)
                return;

            _isExpanded = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(ArrowText));
        }
    }
}