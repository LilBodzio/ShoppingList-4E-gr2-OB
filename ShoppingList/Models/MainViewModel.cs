using System.Collections.ObjectModel;
using System.Windows.Input;
using Microsoft.Maui.ApplicationModel.DataTransfer;
using Microsoft.Maui.Storage;

namespace ShoppingList.Models;

public class MainViewModel : ObservableObject
{
    private static readonly FilePickerFileType ImportFileType = new(new Dictionary<DevicePlatform, IEnumerable<string>>
    {
        { DevicePlatform.Android, new[] { "*/*" } },
        { DevicePlatform.iOS, new[] { "public.json", "public.text" } },
        { DevicePlatform.MacCatalyst, new[] { "public.json", "public.text" } },
        { DevicePlatform.WinUI, new[] { ".json" } }
    });

    private static readonly string[] SortLabels = { "Kategorie", "Nazwa", "Ilość" };

    private static MainViewModel? _shared;

    private readonly ProductRepository _repository = new();
    private readonly ProductList _productList;
    private string _newName = string.Empty;
    private string _newUnit = "szt.";
    private string? _newCategory;
    private string _newCategoryName = string.Empty;
    private bool _newIsOptional;
    private bool _isTransferring;
    private SortMode _sortMode = SortMode.Category;
    private bool _isSortDescending;

    public MainViewModel()
    {
        AddCommand = new Command(AddProduct, CanAddProduct);
        AddCategoryCommand = new Command(AddCategory, () => !string.IsNullOrWhiteSpace(NewCategoryName));
        ExportCommand = new Command(async () => await RunTransferAsync(ExportAsync, "Eksport"));
        ImportCommand = new Command(async () => await RunTransferAsync(ImportAsync, "Import"));
        ToggleSortDirectionCommand = new Command(ToggleSortDirection);

        _productList = _repository.Load();
        var migrated = _productList.EnsureCategories();

        foreach (var name in _productList.Categories)
        {
            Categories.Add(new CategoryViewModel(name));
            CategoryNames.Add(name);
        }

        foreach (var product in _productList.Products)
            AddToCategory(CreateViewModel(product));

        NewCategory = _productList.FindCategory(ProductList.FallbackCategory) ?? CategoryNames.FirstOrDefault();

        if (migrated)
            Save();
    }

    public static MainViewModel Shared => _shared ??= new MainViewModel();

    public ObservableCollection<CategoryViewModel> Categories { get; } = new();
    public ObservableCollection<string> CategoryNames { get; } = new();
    public IReadOnlyList<string> Units { get; } = new[] { "szt.", "kg", "g", "l", "ml", "opak." };
    public Command AddCommand { get; }
    public Command AddCategoryCommand { get; }
    public ICommand ExportCommand { get; }
    public ICommand ImportCommand { get; }
    public ICommand ToggleSortDirectionCommand { get; }
    public ObservableCollection<ProductViewModel> SortedProducts { get; } = new();
    public IReadOnlyList<string> SortOptions => SortLabels;
    public bool IsGroupedByCategory => _sortMode == SortMode.Category;
    public bool IsSortedFlat => !IsGroupedByCategory;
    public string SortDirectionText => _isSortDescending ? "Malejąco ▼" : "Rosnąco ▲";

    public string SelectedSortOption
    {
        get => SortLabels[(int)_sortMode];
        set
        {
            var index = Array.IndexOf(SortLabels, value);

            if (index < 0 || (SortMode)index == _sortMode)
                return;

            _sortMode = (SortMode)index;
            OnPropertyChanged();
            OnPropertyChanged(nameof(IsGroupedByCategory));
            OnPropertyChanged(nameof(IsSortedFlat));
            RefreshSortedProducts();
        }
    }

    public string NewName
    {
        get => _newName;
        set
        {
            _newName = value ?? string.Empty;
            OnPropertyChanged();
            AddCommand.ChangeCanExecute();
        }
    }

    public string NewUnit
    {
        get => _newUnit;
        set { _newUnit = value; OnPropertyChanged(); }
    }

    public string? NewCategory
    {
        get => _newCategory;
        set
        {
            _newCategory = value;
            OnPropertyChanged();
            AddCommand.ChangeCanExecute();
        }
    }

    public string NewCategoryName
    {
        get => _newCategoryName;
        set
        {
            _newCategoryName = value ?? string.Empty;
            OnPropertyChanged();
            AddCategoryCommand.ChangeCanExecute();
        }
    }

    public bool NewIsOptional
    {
        get => _newIsOptional;
        set { _newIsOptional = value; OnPropertyChanged(); }
    }
    private bool CanAddProduct() =>
        !string.IsNullOrWhiteSpace(NewName) && _productList.HasCategory(NewCategory);

    private void AddProduct()
    {
        if (!CanAddProduct())
            return;

        var category = _productList.FindCategory(NewCategory)!;
        var product = new Product
        {
            Name = NewName.Trim(),
            Unit = NewUnit,
            Category = category,
            IsOptional = NewIsOptional
        };
        _productList.Add(product);
        AddToCategory(CreateViewModel(product));

        var categoryViewModel = Categories.FirstOrDefault(item => item.Name == category);

        if (categoryViewModel is not null)
            categoryViewModel.IsExpanded = true;

        NewName = string.Empty;
        NewIsOptional = false;
        Save();
    }

    public (int Added, int Merged) AddIngredients(IEnumerable<Ingredient> ingredients)
    {
        int added = 0, merged = 0;

        foreach (var ingredient in ingredients)
        {
            if (string.IsNullOrWhiteSpace(ingredient.Name))
                continue;

            var categoryName = GetOrCreateCategory(
                string.IsNullOrWhiteSpace(ingredient.Category) ? ProductList.FallbackCategory : ingredient.Category,
                out _)!;
            var category = Categories.First(item => item.Name == categoryName);
            var name = ingredient.Name.Trim();

            var existing = category.Products.FirstOrDefault(item =>
                !item.IsPurchased &&
                item.Unit == ingredient.Unit &&
                string.Equals(item.Name, name, StringComparison.OrdinalIgnoreCase));

            if (existing is not null)
            {
                existing.ChangeQuantity(ingredient.Quantity);

                if (!ingredient.IsOptional)
                    existing.IsOptional = false;

                merged++;
            }
            else
            {
                var product = new Product
                {
                    Name = name,
                    Unit = string.IsNullOrWhiteSpace(ingredient.Unit) ? "szt." : ingredient.Unit,
                    Category = categoryName,
                    Quantity = ingredient.Quantity,
                    IsOptional = ingredient.IsOptional
                };

                _productList.Add(product);
                AddToCategory(CreateViewModel(product));
                added++;
            }

            category.IsExpanded = true;
        }

        Save();
        return (added, merged);
    }

    private void AddCategory()
    {
        var name = GetOrCreateCategory(NewCategoryName, out var created);

        if (name is null)
            return;

        if (created)
            Save();

        NewCategory = name;
        NewCategoryName = string.Empty;
    }

    private string? GetOrCreateCategory(string? name, out bool created)
    {
        created = false;
        var trimmed = name?.Trim();

        if (string.IsNullOrEmpty(trimmed))
            return null;

        var existing = _productList.FindCategory(trimmed);

        if (existing is not null)
            return existing;

        _productList.AddCategory(trimmed);
        Categories.Add(new CategoryViewModel(trimmed));
        CategoryNames.Add(trimmed);
        created = true;
        return trimmed;
    }

    private async Task ExportAsync()
    {
        if (_productList.Products.Count == 0)
        {
            await ShowAlertAsync("Eksport", "Lista jest pusta - nie ma czego eksportować.");
            return;
        }

        var path = await ShoppingListTransfer.WriteExportFileAsync(_productList);

        await Share.Default.RequestAsync(new ShareFileRequest
        {
            Title = "Udostępnij listę zakupów",
            File = new ShareFile(path)
        });
    }

    private async Task ImportAsync()
    {
        var file = await FilePicker.Default.PickAsync(new PickOptions
        {
            PickerTitle = "Wybierz plik z listą zakupów",
            FileTypes = ImportFileType
        });

        if (file is null)
            return;

        await using var stream = await file.OpenReadAsync();
        using var reader = new StreamReader(stream);
        var json = await reader.ReadToEndAsync();

        var import = ShoppingListTransfer.Read(json);

        if (import is null)
        {
            await ShowAlertAsync("Import", "To nie jest poprawny plik z listą zakupów (lub pochodzi z nowszej wersji aplikacji).");
            return;
        }

        var (added, skipped, newCategories) = MergeImport(import);

        if (added > 0 || newCategories > 0)
            Save();

        await ShowAlertAsync("Import zakończony",
            $"Dodane produkty: {added}\n" +
            $"Pominięte (duplikaty lub błędne wpisy): {skipped}\n" +
            $"Nowe kategorie: {newCategories}");
    }

    private (int Added, int Skipped, int NewCategories) MergeImport(ShoppingListExport import)
    {
        int added = 0, skipped = 0, newCategories = 0;

        foreach (var name in import.Categories)
        {
            GetOrCreateCategory(name, out var created);

            if (created)
                newCategories++;
        }

        foreach (var item in import.Products)
        {
            if (item is null || string.IsNullOrWhiteSpace(item.Name))
            {
                skipped++;
                continue;
            }

            var categoryName = string.IsNullOrWhiteSpace(item.Category) ? ProductList.FallbackCategory : item.Category;
            var category = GetOrCreateCategory(categoryName, out var created)!;

            if (created)
                newCategories++;

            var name = item.Name.Trim();

            var isDuplicate = _productList.Products.Any(existing =>
                existing.Category == category &&
                string.Equals(existing.Name, name, StringComparison.OrdinalIgnoreCase));

            if (isDuplicate)
            {
                skipped++;
                continue;
            }

            var product = new Product
            {
                Name = name,
                Unit = string.IsNullOrWhiteSpace(item.Unit) ? "szt." : item.Unit,
                Category = category,
                Quantity = Math.Max(0, item.Quantity),
                IsPurchased = false,
                IsOptional = item.IsOptional
            };

            _productList.Add(product);
            AddToCategory(CreateViewModel(product));
            added++;
        }

        return (added, skipped, newCategories);
    }

    private async Task RunTransferAsync(Func<Task> action, string title)
    {
        if (_isTransferring)
            return;

        _isTransferring = true;

        try
        {
            await action();
        }
        catch (Exception exception)
        {
            await ShowAlertAsync(title, $"Operacja nie powiodła się: {exception.Message}");
        }
        finally
        {
            _isTransferring = false;
        }
    }

    internal static Task ShowAlertAsync(string title, string message)
    {
        var page = Application.Current?.Windows.FirstOrDefault()?.Page;
        return page is null ? Task.CompletedTask : page.DisplayAlert(title, message, "OK");
    }

    internal static async Task<bool> ConfirmAsync(string title, string message, string accept)
    {
        var page = Application.Current?.Windows.FirstOrDefault()?.Page;
        return page is not null && await page.DisplayAlert(title, message, accept, "Anuluj");
    }

    private ProductViewModel CreateViewModel(Product product)
    {
        var viewModel = new ProductViewModel(product);
        viewModel.Changed += _ => Save();
        viewModel.PurchaseToggled += MoveProduct;
        viewModel.DeleteRequested += DeleteProduct;
        viewModel.OrderChanged += _ => RefreshSortedProducts();
        return viewModel;
    }

    private void AddToCategory(ProductViewModel product)
    {
        var category = Categories.FirstOrDefault(item => item.Name == product.Product.Category);
        category?.AddInOrder(product);
        RefreshSortedProducts();
    }

    private void ToggleSortDirection()
    {
        _isSortDescending = !_isSortDescending;
        OnPropertyChanged(nameof(SortDirectionText));
        RefreshSortedProducts();
    }

    private IEnumerable<ProductViewModel> SortProducts()
    {
        var products = Categories
            .SelectMany(category => category.Products)
            .OrderBy(product => product.IsPurchased);

        return _sortMode switch
        {
            SortMode.Name => _isSortDescending
                ? products.ThenByDescending(product => product.Name, StringComparer.CurrentCultureIgnoreCase)
                : products.ThenBy(product => product.Name, StringComparer.CurrentCultureIgnoreCase),
            SortMode.Quantity => (_isSortDescending
                    ? products.ThenByDescending(product => product.Product.Quantity)
                    : products.ThenBy(product => product.Product.Quantity))
                .ThenBy(product => product.Name, StringComparer.CurrentCultureIgnoreCase),
            _ => products
        };
    }

    private void RefreshSortedProducts()
    {
        if (IsGroupedByCategory)
        {
            if (SortedProducts.Count > 0)
                SortedProducts.Clear();

            return;
        }

        var sorted = SortProducts().ToList();

        if (sorted.SequenceEqual(SortedProducts))
            return;

        SortedProducts.Clear();

        foreach (var product in sorted)
            SortedProducts.Add(product);
    }

    private void MoveProduct(ProductViewModel product)
    {
        MainThread.BeginInvokeOnMainThread(() =>
        {
            var category = Categories.FirstOrDefault(item => item.Contains(product));

            if (category is null)
                return;

            category.Remove(product);
            category.AddInOrder(product);
            _productList.MoveToEnd(product.Product);
            RefreshSortedProducts();
            Save();
        });
    }

    private void DeleteProduct(ProductViewModel product)
    {
        var category = Categories.FirstOrDefault(item => item.Contains(product));

        if (category is null)
            return;

        category.Remove(product);
        _productList.Remove(product.Product);
        RefreshSortedProducts();
        Save();
    }

    private void Save() => _repository.Save(_productList);
}