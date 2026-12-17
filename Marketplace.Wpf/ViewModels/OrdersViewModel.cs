using System.Collections.ObjectModel;
using System.Windows.Input;
using Marketplace.Wpf.Infrastructure;
using Marketplace.Wpf.Models;

namespace Marketplace.Wpf.ViewModels;

public class OrdersViewModel : ViewModelBase
{
    private const string Newest = "Сначала новые";
    private const string Oldest = "Сначала старые";

    private string _selectedSort = Newest;

    public OrdersViewModel(INavigator nav) : base(nav)
    {
        ReloadCommand = new AsyncCommand(LoadAsync);
        OpenCommand = new RelayCommand(p => Nav.GoOrder(((OrderModel)p!).Id));
    }

    public ObservableCollection<OrderModel> Orders { get; } = new();
    public string[] SortOptions { get; } = { Newest, Oldest };
    public bool IsEmpty => Orders.Count == 0;

    public string SelectedSort
    {
        get => _selectedSort;
        set { if (Set(ref _selectedSort, value)) ReloadCommand.Execute(null); }
    }

    public ICommand ReloadCommand { get; }
    public ICommand OpenCommand { get; }

    public override async Task LoadAsync()
    {
        var sort = SelectedSort == Oldest ? "oldest" : "newest";
        var orders = await ApiClient.GetAsync<List<OrderModel>>($"api/orders?sort={sort}");
        Orders.Clear();
        foreach (var o in orders) Orders.Add(o);
        OnPropertyChanged(nameof(IsEmpty));
    }
}
