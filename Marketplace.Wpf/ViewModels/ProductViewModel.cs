using System.Collections.ObjectModel;
using System.Windows.Input;
using Marketplace.Wpf.Infrastructure;
using Marketplace.Wpf.Models;

namespace Marketplace.Wpf.ViewModels;

public class ProductViewModel : ViewModelBase
{
    private readonly int _productId;
    private ProductModel? _product;
    private int _quantity = 1;
    private int _newRating = 5;
    private string _newText = "";

    public ProductViewModel(INavigator nav, int productId) : base(nav)
    {
        _productId = productId;

        BackCommand = new RelayCommand(_ => Nav.GoCatalog());
        AddToCartCommand = new AsyncCommand(async () =>
        {
            if (!Nav.RequireAuth("добавить товар в корзину")) return;
            await ApiClient.PostAsync("api/cart/items", new { productId = _productId, quantity = Quantity });
            Dialogs.Info("Товар добавлен в корзину");
        });
        BuyNowCommand = new RelayCommand(_ =>
        {
            if (!Nav.RequireAuth("купить товар") || Product == null) return;
            if (Quantity < 1) { Dialogs.Info("Количество должно быть не меньше 1"); return; }
            Nav.GoBuyNow(Product, Quantity);
        });
        FavoriteCommand = new AsyncCommand(async () =>
        {
            if (!Nav.RequireAuth("добавить товар в избранное")) return;
            await ApiClient.PostAsync($"api/favorites/{_productId}");
            Dialogs.Info("Товар добавлен в избранное");
        });
        SubmitReviewCommand = new AsyncCommand(async () =>
        {
            if (!Nav.RequireAuth("оставить отзыв")) return;
            await ApiClient.PostAsync($"api/products/{_productId}/reviews", new { rating = NewRating, text = NewText });
            NewText = "";
            await LoadAsync();
        });
        DeleteReviewCommand = new AsyncCommand(async p =>
        {
            if (!Dialogs.Confirm("Удалить этот отзыв?")) return;
            await ApiClient.DeleteAsync($"api/reviews/{((ReviewModel)p!).Id}");
            await LoadAsync();
        });
    }

    public ProductModel? Product { get => _product; private set => Set(ref _product, value); }
    public ObservableCollection<ReviewModel> Reviews { get; } = new();
    public int[] RatingOptions { get; } = { 5, 4, 3, 2, 1 };

    public int Quantity { get => _quantity; set => Set(ref _quantity, value); }
    public int NewRating { get => _newRating; set => Set(ref _newRating, value); }
    public string NewText { get => _newText; set => Set(ref _newText, value); }

    public ICommand BackCommand { get; }
    public ICommand AddToCartCommand { get; }
    public ICommand BuyNowCommand { get; }
    public ICommand FavoriteCommand { get; }
    public ICommand SubmitReviewCommand { get; }
    public ICommand DeleteReviewCommand { get; }

    public override async Task LoadAsync()
    {
        Product = await ApiClient.GetAsync<ProductModel>($"api/products/{_productId}");
        var reviews = await ApiClient.GetAsync<List<ReviewModel>>($"api/products/{_productId}/reviews");
        Reviews.Clear();
        foreach (var r in reviews) Reviews.Add(r);
    }
}
