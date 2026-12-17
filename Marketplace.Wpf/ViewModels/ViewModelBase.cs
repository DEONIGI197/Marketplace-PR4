using Marketplace.Wpf.Infrastructure;
using Marketplace.Wpf.Models;

namespace Marketplace.Wpf.ViewModels;

/// <summary>Навигация между экранами. VM знают только этот интерфейс, а не друг друга.</summary>
public interface INavigator
{
    void GoCatalog();
    void GoProduct(int productId);
    void GoCart();
    void GoCheckoutCart();
    void GoBuyNow(ProductModel product, int quantity);
    void GoOrders();
    void GoOrder(int orderId);
    void GoFavorites();
    void GoAuth(string? message = null);

    /// <summary>Если пользователь не вошёл - отправляет на экран входа и возвращает false.</summary>
    bool RequireAuth(string action);
}

public abstract class ViewModelBase : ObservableObject
{
    protected ViewModelBase(INavigator nav) => Nav = nav;

    protected INavigator Nav { get; }

    public Session Session => Session.Instance;

    /// <summary>Вызывается при открытии экрана: здесь загружаем данные с API.</summary>
    public virtual Task LoadAsync() => Task.CompletedTask;
}
