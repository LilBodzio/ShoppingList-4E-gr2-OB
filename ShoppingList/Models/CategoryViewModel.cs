using System.Collections.ObjectModel;
using System.Windows.Input;

namespace ShoppingList.Models;

public class CategoryViewModel : ObservableObject
{
    private bool _isExpanded;

    public CategoryViewModel(string name)
    {
        Name = name;
        ToggleCommand = new Command(() => IsExpanded = !IsExpanded);
        Products.CollectionChanged += (_, _) => OnPropertyChanged(nameof(CountText));
    }

    public string Name { get; }
    public ObservableCollection<ProductViewModel> Products { get; } = new();
    public ICommand ToggleCommand { get; }

    public string CountText => Products.Count.ToString();
    public string ArrowText => IsExpanded ? "▼" : "▶";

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

    public bool Contains(ProductViewModel product) => Products.Contains(product);

    public void Remove(ProductViewModel product) => Products.Remove(product);

    public void AddInOrder(ProductViewModel product)
    {
        var index = 0;

        if (product.IsPurchased)
            index = Products.Count;
        else
            while (index < Products.Count && !Products[index].IsPurchased)
                index++;

        Products.Insert(index, product);
    }
}
