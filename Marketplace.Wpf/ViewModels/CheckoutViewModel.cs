using System.Collections.ObjectModel;
using System.Windows.Input;
using Marketplace.Wpf.Infrastructure;
using Marketplace.Wpf.Models;

namespace Marketplace.Wpf.ViewModels;

public class CheckoutLine
{
    public string Name { get; set; } = "";
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal LineTotal { get; set; }
}

/// <summary>
/// Оформление заказа. Если product == null - оформляем корзину, иначе "купить сейчас".
/// Подсказка про 600 ₽ здесь только для удобства: настоящую проверку делает API.
/// </summary>
public class CheckoutViewModel : ViewModelBase
{
    private const decimal DeliveryMinTotal = 600m;

    private readonly ProductModel? _product;
    private readonly int _quantity;
    private decimal _total;
    private bool _isDelivery;
    private string _address = "";
    private PickupPointModel? _selectedPickupPoint;

    public CheckoutViewModel(INavigator nav, ProductModel? product, int quantity) : base(nav)
    {
        _product = product;
        _quantity = quantity;
        ConfirmCommand = new AsyncCommand(ConfirmAsync);
        BackCommand = new RelayCommand(_ => { if (_product == null) Nav.GoCart(); else Nav.GoProduct(_product.Id); });
    }

    public ObservableCollection<CheckoutLine> Lines { get; } = new();
    public ObservableCollection<PickupPointModel> PickupPoints { get; } = new();

    public decimal Total { get => _total; private set => Set(ref _total, value); }
    public bool CanDeliver => Total >= DeliveryMinTotal;
    public string DeliveryHint => CanDeliver
        ? "Доступна доставка по адресу или самовывоз"
        : $"Сумма заказа меньше {DeliveryMinTotal:0} ₽ - доступен только самовывоз из ПВЗ";

    public bool IsDelivery
    {
        get => _isDelivery;
        set
        {
            if (!Set(ref _isDelivery, value)) return;
            OnPropertyChanged(nameof(IsPickup));
        }
    }

    public bool IsPickup
    {
        get => !_isDelivery;
        set => IsDelivery = !value;
    }

    public string Address { get => _address; set => Set(ref _address, value); }
    public PickupPointModel? SelectedPickupPoint { get => _selectedPickupPoint; set => Set(ref _selectedPickupPoint, value); }

    public ICommand ConfirmCommand { get; }
    public ICommand BackCommand { get; }

    public override async Task LoadAsync()
    {
        var points = await ApiClient.GetAsync<List<PickupPointModel>>("api/pickup-points");
        PickupPoints.Clear();
        foreach (var p in points) PickupPoints.Add(p);
        SelectedPickupPoint = PickupPoints.FirstOrDefault();

        Lines.Clear();
        if (_product == null)
        {
            var cart = await ApiClient.GetAsync<CartModel>("api/cart");
            foreach (var i in cart.Items)
                Lines.Add(new CheckoutLine { Name = i.ProductName, Quantity = i.Quantity, UnitPrice = i.UnitPrice, LineTotal = i.LineTotal });
        }
        else
        {
            Lines.Add(new CheckoutLine
            {
                Name = _product.Name,
                Quantity = _quantity,
                UnitPrice = _product.Price,
                LineTotal = _product.Price * _quantity
            });
        }

        Total = Lines.Sum(l => l.LineTotal);
        IsDelivery = false;
        OnPropertyChanged(nameof(CanDeliver));
        OnPropertyChanged(nameof(DeliveryHint));
    }

    private async Task ConfirmAsync()
    {
        if (Lines.Count == 0) { Dialogs.Info("Нечего оформлять"); return; }
        if (IsDelivery && string.IsNullOrWhiteSpace(Address)) { Dialogs.Info("Укажите адрес доставки"); return; }
        if (!IsDelivery && SelectedPickupPoint == null) { Dialogs.Info("Выберите пункт выдачи"); return; }

        var method = IsDelivery ? "Delivery" : "Pickup";
        var address = IsDelivery ? Address.Trim() : null;
        int? pickupPointId = IsDelivery ? null : SelectedPickupPoint!.Id;

        OrderModel order = _product == null
            ? await ApiClient.PostAsync<OrderModel>("api/orders/from-cart",
                new { deliveryMethod = method, address, pickupPointId })
            : await ApiClient.PostAsync<OrderModel>("api/orders/buy-now",
                new { productId = _product.Id, quantity = _quantity, deliveryMethod = method, address, pickupPointId });

        Dialogs.Info($"Заказ №{order.Id} оформлен на сумму {order.TotalAmount:N2} ₽");
        Nav.GoOrder(order.Id);
    }
}
