using System.Windows.Input;
using Marketplace.Wpf.Infrastructure;
using Marketplace.Wpf.Models;

namespace Marketplace.Wpf.ViewModels;

public class OrderDetailViewModel : ViewModelBase
{
    private readonly int _orderId;
    private OrderModel? _order;

    public OrderDetailViewModel(INavigator nav, int orderId) : base(nav)
    {
        _orderId = orderId;
        BackCommand = new RelayCommand(_ => Nav.GoOrders());
    }

    public OrderModel? Order { get => _order; private set => Set(ref _order, value); }
    public ICommand BackCommand { get; }

    public override async Task LoadAsync() =>
        Order = await ApiClient.GetAsync<OrderModel>($"api/orders/{_orderId}");
}
