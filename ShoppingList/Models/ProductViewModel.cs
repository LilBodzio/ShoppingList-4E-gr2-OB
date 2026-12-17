using System.Globalization;
using System.Windows.Input;

namespace ShoppingList.Models;

public class ProductViewModel : ObservableObject
{
    private string _quantityText;

    public ProductViewModel(Product product)
    {
        Product = product;
        _quantityText = FormatQuantity();
        IncreaseCommand = new Command(() => ChangeQuantity(1));
        DecreaseCommand = new Command(() => ChangeQuantity(-1));
        DeleteCommand = new Command(() => DeleteRequested?.Invoke(this));
    }

    public event Action<ProductViewModel>? Changed;
    public event Action<ProductViewModel>? PurchaseToggled;
    public event Action<ProductViewModel>? DeleteRequested;
    public event Action<ProductViewModel>? OrderChanged;

    public Product Product { get; }
    public string Name => Product.Name;
    public string Unit => Product.Unit;
    public ICommand IncreaseCommand { get; }
    public ICommand DecreaseCommand { get; }
    public ICommand DeleteCommand { get; }

    public bool IsPurchased
    {
        get => Product.IsPurchased;
        set
        {
            if (Product.IsPurchased == value)
                return;

            Product.IsPurchased = value;
            OnPropertyChanged();
            PurchaseToggled?.Invoke(this);
        }
    }

    public bool IsOptional
    {
        get => Product.IsOptional;
        set
        {
            if (Product.IsOptional == value)
                return;

            Product.IsOptional = value;
            OnPropertyChanged();
            Changed?.Invoke(this);
        }
    }

    public string QuantityText
    {
        get => _quantityText;
        set
        {
            if (_quantityText == value)
                return;

            _quantityText = value ?? string.Empty;
            var normalized = _quantityText.Replace(',', '.');

            if (decimal.TryParse(normalized, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var quantity))
            {
                Product.Quantity = quantity;
                Changed?.Invoke(this);
            }
        }
    }

    public void RefreshQuantityText()
    {
        _quantityText = FormatQuantity();
        OnPropertyChanged(nameof(QuantityText));
        OrderChanged?.Invoke(this);
    }

    public void ChangeQuantity(decimal difference)
    {
        Product.Quantity = Math.Max(0, Product.Quantity + difference);
        RefreshQuantityText();
        Changed?.Invoke(this);
    }

    private string FormatQuantity() => Product.Quantity.ToString("0.###", CultureInfo.CurrentCulture);
}