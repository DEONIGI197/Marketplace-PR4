using System.Windows.Input;
using Marketplace.Wpf.Infrastructure;
using Marketplace.Wpf.Models;

namespace Marketplace.Wpf.ViewModels;

public class MainViewModel : ObservableObject, INavigator
{
    private ViewModelBase? _currentView;

    public MainViewModel()
    {
        ShowCatalogCommand = new RelayCommand(_ => GoCatalog());
        ShowFavoritesCommand = new RelayCommand(_ => { if (RequireAuth("открыть избранное")) GoFavorites(); });
        ShowCartCommand = new RelayCommand(_ => { if (RequireAuth("открыть корзину")) GoCart(); });
        ShowOrdersCommand = new RelayCommand(_ => { if (RequireAuth("посмотреть заказы")) GoOrders(); });
        ShowAdminCommand = new RelayCommand(_ => Navigate(new AdminViewModel(this)));
        ShowAuthCommand = new RelayCommand(_ => GoAuth());
        LogoutCommand = new RelayCommand(_ => { Session.Instance.SignOut(); GoCatalog(); });
    }

    public ViewModelBase? CurrentView
    {
        get => _currentView;
        private set => Set(ref _currentView, value);
    }

    public Session Session => Session.Instance;

    public ICommand ShowCatalogCommand { get; }
    public ICommand ShowFavoritesCommand { get; }
    public ICommand ShowCartCommand { get; }
    public ICommand ShowOrdersCommand { get; }
    public ICommand ShowAdminCommand { get; }
    public ICommand ShowAuthCommand { get; }
    public ICommand LogoutCommand { get; }

    // ----- INavigator -----
    public void GoCatalog() => Navigate(new CatalogViewModel(this));
    public void GoProduct(int productId) => Navigate(new ProductViewModel(this, productId));
    public void GoCart() => Navigate(new CartViewModel(this));
    public void GoCheckoutCart() => Navigate(new CheckoutViewModel(this, null, 0));
    public void GoBuyNow(ProductModel product, int quantity) => Navigate(new CheckoutViewModel(this, product, quantity));
    public void GoOrders() => Navigate(new OrdersViewModel(this));
    public void GoOrder(int orderId) => Navigate(new OrderDetailViewModel(this, orderId));
    public void GoFavorites() => Navigate(new FavoritesViewModel(this));
    public void GoAuth(string? message = null) => Navigate(new AuthViewModel(this, message));

    public bool RequireAuth(string action)
    {
        if (Session.IsAuthenticated) return true;
        GoAuth($"Войдите в аккаунт, чтобы {action}");
        return false;
    }

    public async void Navigate(ViewModelBase vm)
    {
        CurrentView = vm;
        try { await vm.LoadAsync(); }
        catch (Exception ex) { Dialogs.Error(ex); }
    }
}
