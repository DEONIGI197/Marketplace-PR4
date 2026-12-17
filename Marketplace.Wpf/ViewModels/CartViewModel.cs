using System.Collections.ObjectModel;
using System.Windows.Input;
using Marketplace.Wpf.Infrastructure;
using Marketplace.Wpf.Models;

namespace Marketplace.Wpf.ViewModels;

public class CartViewModel : ViewModelBase
{
    private decimal _total;

    public CartViewModel(INavigator nav) : base(nav)
    {
        IncreaseCommand = new AsyncCommand(p => ChangeQuantityAsync((CartItemModel)p!, +1));
        DecreaseCommand = new AsyncCommand(p => ChangeQuantityAsync((CartItemModel)p!, -1));
        RemoveCommand = new AsyncCommand(async p =>
        {
            await ApiClient.DeleteAsync($"api/cart/items/{((CartItemModel)p!).ProductId}");
            await LoadAsync();
        });
        CheckoutCommand = new RelayCommand(_ => Nav.GoCheckoutCart(), _ => Items.Count > 0 && Items.All(i => i.CanBuy));
        ContinueCommand = new RelayCommand(_ => Nav.GoCatalog());
    }

    public ObservableCollection<CartItemModel> Items { get; } = new();
    public decimal Total { get => _total; private set => Set(ref _total, value); }
    public bool IsEmpty => Items.Count == 0;

    public ICommand IncreaseCommand { get; }
    public ICommand DecreaseCommand { get; }
    public ICommand RemoveCommand { get; }
    public ICommand CheckoutCommand { get; }
    public ICommand ContinueCommand { get; }

    public override async Task LoadAsync()
    {
        var cart = await ApiClient.GetAsync<CartModel>("api/cart");
        Items.Clear();
        foreach (var i in cart.Items) Items.Add(i);
        Total = cart.Total;
        OnPropertyChanged(nameof(IsEmpty));
    }

    private async Task ChangeQuantityAsync(CartItemModel item, int delta)
    {
        var quantity = item.Quantity + delta;
        if (quantity < 1) return;

        try
        {
            await ApiClient.PutAsync($"api/cart/items/{item.ProductId}", new { quantity });
        }
        finally
        {
            await LoadAsync(); // актуализируем корзину даже если сервер отказал (например, нет столько на складе)
        }
    }
}
