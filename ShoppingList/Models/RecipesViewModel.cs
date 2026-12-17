using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows.Input;

namespace ShoppingList.Models;

public class RecipesViewModel : ObservableObject
{
    private readonly MainViewModel _main;
    private readonly RecipeRepository _repository = new();
    private readonly RecipeBook _book;
    private bool _isFormVisible;
    private string _newRecipeName = string.Empty;
    private string _newRecipeDescription = string.Empty;
    private string _draftName = string.Empty;
    private string _draftQuantityText = "1";
    private string _draftUnit = "szt.";
    private string? _draftCategory;
    private bool _draftIsOptional;

    public RecipesViewModel(MainViewModel main)
    {
        _main = main;
        ToggleFormCommand = new Command(() => IsFormVisible = !IsFormVisible);
        AddIngredientCommand = new Command(AddDraftIngredient, CanAddDraftIngredient);
        SaveRecipeCommand = new Command(async () => await SaveRecipeAsync(), CanSaveRecipe);
        DraftIngredients.CollectionChanged += (_, _) => SaveRecipeCommand.ChangeCanExecute();

        _book = _repository.Load();

        foreach (var recipe in PredefinedRecipes.Create())
            AddRecipe(recipe);

        foreach (var recipe in _book.Recipes)
            AddRecipe(recipe);

        DraftCategory = _main.CategoryNames.Contains(ProductList.FallbackCategory)
            ? ProductList.FallbackCategory
            : _main.CategoryNames.FirstOrDefault();
    }

    public ObservableCollection<RecipeViewModel> Recipes { get; } = new();
    public ObservableCollection<IngredientViewModel> DraftIngredients { get; } = new();
    public IReadOnlyList<string> Units => _main.Units;
    public ObservableCollection<string> CategoryNames => _main.CategoryNames;

    public ICommand ToggleFormCommand { get; }
    public Command AddIngredientCommand { get; }
    public Command SaveRecipeCommand { get; }

    public string FormButtonText => IsFormVisible ? "Zwiń formularz" : "＋ Nowy przepis";

    public bool IsFormVisible
    {
        get => _isFormVisible;
        set
        {
            _isFormVisible = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(FormButtonText));
        }
    }

    public string NewRecipeName
    {
        get => _newRecipeName;
        set
        {
            _newRecipeName = value ?? string.Empty;
            OnPropertyChanged();
            SaveRecipeCommand.ChangeCanExecute();
        }
    }

    public string NewRecipeDescription
    {
        get => _newRecipeDescription;
        set { _newRecipeDescription = value ?? string.Empty; OnPropertyChanged(); }
    }

    public string DraftName
    {
        get => _draftName;
        set
        {
            _draftName = value ?? string.Empty;
            OnPropertyChanged();
            AddIngredientCommand.ChangeCanExecute();
        }
    }

    public string DraftQuantityText
    {
        get => _draftQuantityText;
        set
        {
            _draftQuantityText = value ?? string.Empty;
            OnPropertyChanged();
            AddIngredientCommand.ChangeCanExecute();
        }
    }

    public string DraftUnit
    {
        get => _draftUnit;
        set { _draftUnit = value; OnPropertyChanged(); }
    }

    public string? DraftCategory
    {
        get => _draftCategory;
        set
        {
            _draftCategory = value;
            OnPropertyChanged();
            AddIngredientCommand.ChangeCanExecute();
        }
    }

    public bool DraftIsOptional
    {
        get => _draftIsOptional;
        set { _draftIsOptional = value; OnPropertyChanged(); }
    }

    private static bool TryParseQuantity(string text, out decimal quantity) =>
        decimal.TryParse(text.Trim().Replace(',', '.'), NumberStyles.AllowDecimalPoint,
            CultureInfo.InvariantCulture, out quantity) && quantity > 0;

    // An ingredient can only use a category that already exists.
    private bool CanAddDraftIngredient() =>
        !string.IsNullOrWhiteSpace(DraftName) &&
        TryParseQuantity(DraftQuantityText, out _) &&
        DraftCategory is not null &&
        _main.CategoryNames.Contains(DraftCategory);

    private bool CanSaveRecipe() =>
        !string.IsNullOrWhiteSpace(NewRecipeName) && DraftIngredients.Count > 0;

    private void AddDraftIngredient()
    {
        if (!CanAddDraftIngredient() || !TryParseQuantity(DraftQuantityText, out var quantity))
            return;

        var ingredient = new Ingredient
        {
            Name = DraftName.Trim(),
            Quantity = quantity,
            Unit = DraftUnit,
            Category = DraftCategory!,
            IsOptional = DraftIsOptional
        };

        var viewModel = new IngredientViewModel(ingredient);
        viewModel.RemoveRequested += item => DraftIngredients.Remove(item);
        DraftIngredients.Add(viewModel);

        DraftName = string.Empty;
        DraftQuantityText = "1";
        DraftIsOptional = false;
    }

    private async Task SaveRecipeAsync()
    {
        if (!CanSaveRecipe())
            return;

        var name = NewRecipeName.Trim();

        if (Recipes.Any(item => string.Equals(item.Name, name, StringComparison.OrdinalIgnoreCase)))
        {
            await MainViewModel.ShowAlertAsync("Nowy przepis", "Przepis o takiej nazwie już istnieje.");
            return;
        }

        var recipe = new Recipe
        {
            Name = name,
            Description = NewRecipeDescription.Trim(),
            Ingredients = DraftIngredients.Select(item => item.Ingredient).ToList()
        };

        _book.Recipes.Add(recipe);
        Save();

        AddRecipe(recipe).IsExpanded = true;

        NewRecipeName = string.Empty;
        NewRecipeDescription = string.Empty;
        DraftIngredients.Clear();
        IsFormVisible = false;
    }

    private RecipeViewModel AddRecipe(Recipe recipe)
    {
        var viewModel = new RecipeViewModel(recipe);
        viewModel.AddRequested += OnAddRequested;
        viewModel.DeleteRequested += OnDeleteRequested;
        Recipes.Add(viewModel);
        return viewModel;
    }

    private async void OnAddRequested(RecipeViewModel recipe)
    {
        try
        {
            var selected = recipe.Ingredients
                .Where(item => item.IsSelected)
                .Select(item => item.Ingredient)
                .ToList();

            if (selected.Count == 0)
            {
                await MainViewModel.ShowAlertAsync("Dodaj do listy", "Zaznacz przynajmniej jeden składnik.");
                return;
            }

            var (added, merged) = _main.AddIngredients(selected);

            await MainViewModel.ShowAlertAsync($"Przepis „{recipe.Name}”",
                $"Nowe produkty na liście: {added}\n" +
                $"Zwiększona ilość istniejących: {merged}");
        }
        catch (Exception exception)
        {
            await MainViewModel.ShowAlertAsync("Dodaj do listy", $"Operacja nie powiodła się: {exception.Message}");
        }
    }

    private async void OnDeleteRequested(RecipeViewModel recipe)
    {
        try
        {
            if (!recipe.CanDelete)
                return;

            var confirmed = await MainViewModel.ConfirmAsync("Usuń przepis", $"Usunąć przepis „{recipe.Name}”?", "Usuń");

            if (!confirmed)
                return;

            Recipes.Remove(recipe);
            _book.Recipes.Remove(recipe.Recipe);
            Save();
        }
        catch (Exception exception)
        {
            await MainViewModel.ShowAlertAsync("Usuń przepis", $"Operacja nie powiodła się: {exception.Message}");
        }
    }

    private void Save() => _repository.Save(_book);
}