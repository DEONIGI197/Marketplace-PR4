using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows.Input;
using Marketplace.Wpf.Infrastructure;
using Marketplace.Wpf.Models;

namespace Marketplace.Wpf.ViewModels;

public class CatalogViewModel : ViewModelBase
{
    private CategoryModel? _selectedCategory;
    private string _search = "";
    private string _minPrice = "";
    private string _maxPrice = "";
    private string _statusMessage = "";

    public CatalogViewModel(INavigator nav) : base(nav)
    {
        SearchCommand = new AsyncCommand(SearchAsync);
        ResetCommand = new AsyncCommand(async () =>
        {
            Search = "";
            MinPrice = "";
            MaxPrice = "";
            SelectedCategory = Categories.FirstOrDefault();
            await SearchAsync();
        });
        OpenCommand = new RelayCommand(p => Nav.GoProduct(((ProductModel)p!).Id));
        AddToCartCommand = new AsyncCommand(async p =>
        {
            if (!Nav.RequireAuth("добавить товар в корзину")) return;
            var product = (ProductModel)p!;
            await ApiClient.PostAsync("api/cart/items", new { productId = product.Id, quantity = 1 });
            StatusMessage = $"«{product.Name}» добавлен в корзину";
        });
        FavoriteCommand = new AsyncCommand(async p =>
        {
            if (!Nav.RequireAuth("добавить товар в избранное")) return;
            var product = (ProductModel)p!;
            await ApiClient.PostAsync($"api/favorites/{product.Id}");
            StatusMessage = $"«{product.Name}» добавлен в избранное";
        });
    }

    public ObservableCollection<ProductModel> Products { get; } = new();
    public ObservableCollection<CategoryModel> Categories { get; } = new();

    public CategoryModel? SelectedCategory { get => _selectedCategory; set => Set(ref _selectedCategory, value); }
    public string Search { get => _search; set => Set(ref _search, value); }
    public string MinPrice { get => _minPrice; set => Set(ref _minPrice, value); }
    public string MaxPrice { get => _maxPrice; set => Set(ref _maxPrice, value); }
    public string StatusMessage { get => _statusMessage; set => Set(ref _statusMessage, value); }

    public ICommand SearchCommand { get; }
    public ICommand ResetCommand { get; }
    public ICommand OpenCommand { get; }
    public ICommand AddToCartCommand { get; }
    public ICommand FavoriteCommand { get; }

    public override async Task LoadAsync()
    {
        var categories = await ApiClient.GetAsync<List<CategoryModel>>("api/categories");
        Categories.Clear();
        Categories.Add(new CategoryModel { Id = 0, Name = "Все категории" });
        foreach (var c in categories) Categories.Add(c);
        SelectedCategory = Categories[0];

        await SearchAsync();
    }

    private async Task SearchAsync()
    {
        var query = new List<string>();
        if (!string.IsNullOrWhiteSpace(Search))
            query.Add("search=" + Uri.EscapeDataString(Search.Trim()));
        if (SelectedCategory is { Id: > 0 })
            query.Add($"categoryId={SelectedCategory.Id}");
        if (ParseHelper.TryDecimal(MinPrice, out var min))
            query.Add("minPrice=" + min.ToString(CultureInfo.InvariantCulture));
        if (ParseHelper.TryDecimal(MaxPrice, out var max))
            query.Add("maxPrice=" + max.ToString(CultureInfo.InvariantCulture));

        var url = "api/products" + (query.Count > 0 ? "?" + string.Join("&", query) : "");
        var items = await ApiClient.GetAsync<List<ProductModel>>(url);

        Products.Clear();
        foreach (var p in items) Products.Add(p);
        StatusMessage = items.Count == 0 ? "Ничего не найдено" : "";
    }
}
