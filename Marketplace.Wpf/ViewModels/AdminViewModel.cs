using System.Collections.ObjectModel;
using System.Windows.Input;
using Marketplace.Wpf.Infrastructure;
using Marketplace.Wpf.Models;

namespace Marketplace.Wpf.ViewModels;

/// <summary>Админка: четыре вкладки, у каждой своя небольшая VM.</summary>
public class AdminViewModel : ViewModelBase
{
    public AdminViewModel(INavigator nav) : base(nav)
    {
        Categories = new ObservableCollection<CategoryModel>();
        CategoriesTab = new AdminCategoriesViewModel(Categories);
        ProductsTab = new AdminProductsViewModel(Categories);
        PickupPointsTab = new AdminPickupPointsViewModel();
        OrdersTab = new AdminOrdersViewModel();
    }

    /// <summary>Общий список категорий: его меняет вкладка категорий, а читает вкладка товаров.</summary>
    public ObservableCollection<CategoryModel> Categories { get; }

    public AdminProductsViewModel ProductsTab { get; }
    public AdminCategoriesViewModel CategoriesTab { get; }
    public AdminPickupPointsViewModel PickupPointsTab { get; }
    public AdminOrdersViewModel OrdersTab { get; }

    public override async Task LoadAsync()
    {
        await CategoriesTab.LoadAsync();
        await ProductsTab.LoadAsync();
        await PickupPointsTab.LoadAsync();
        await OrdersTab.LoadAsync();
    }
}

// ================= Товары =================
public class AdminProductsViewModel : ObservableObject
{
    private ProductModel? _selected;
    private string _name = "";
    private string _priceText = "";
    private string _description = "";
    private int? _categoryId;
    private string _imagePath = "";
    private string _stockText = "";
    private string _unitsText = "";
    private bool _isAvailable = true;

    public AdminProductsViewModel(ObservableCollection<CategoryModel> categories)
    {
        Categories = categories;
        NewCommand = new RelayCommand(_ => Selected = null);
        SaveCommand = new AsyncCommand(SaveAsync);
        RefreshCommand = new AsyncCommand(LoadAsync);
        ClearForm();
    }

    public ObservableCollection<CategoryModel> Categories { get; }
    public ObservableCollection<ProductModel> Items { get; } = new();

    public ProductModel? Selected
    {
        get => _selected;
        set
        {
            if (!Set(ref _selected, value)) return;
            if (value == null) ClearForm(); else FillForm(value);
            OnPropertyChanged(nameof(FormTitle));
        }
    }

    public string FormTitle => Selected == null ? "Новый товар" : $"Редактирование: {Selected.Name}";

    public string Name { get => _name; set => Set(ref _name, value); }
    public string PriceText { get => _priceText; set => Set(ref _priceText, value); }
    public string Description { get => _description; set => Set(ref _description, value); }
    public int? CategoryId { get => _categoryId; set => Set(ref _categoryId, value); }
    public string ImagePath { get => _imagePath; set => Set(ref _imagePath, value); }
    public string StockText { get => _stockText; set => Set(ref _stockText, value); }
    public string UnitsText { get => _unitsText; set => Set(ref _unitsText, value); }
    public bool IsAvailable { get => _isAvailable; set => Set(ref _isAvailable, value); }

    public ICommand NewCommand { get; }
    public ICommand SaveCommand { get; }
    public ICommand RefreshCommand { get; }

    public async Task LoadAsync()
    {
        var selectedId = Selected?.Id;
        var items = await ApiClient.GetAsync<List<ProductModel>>("api/products");
        Items.Clear();
        foreach (var p in items) Items.Add(p);
        Selected = selectedId == null ? null : Items.FirstOrDefault(p => p.Id == selectedId);
        if (Selected == null && CategoryId == null) CategoryId = Categories.FirstOrDefault()?.Id;
    }

    private void FillForm(ProductModel p)
    {
        Name = p.Name;
        PriceText = p.Price.ToString("0.##");
        Description = p.Description;
        CategoryId = p.CategoryId;
        ImagePath = p.ImagePath ?? "";
        StockText = p.Stock.ToString();
        UnitsText = p.UnitsInPack?.ToString() ?? "";
        IsAvailable = p.IsAvailable;
    }

    private void ClearForm()
    {
        Name = "";
        PriceText = "";
        Description = "";
        CategoryId = Categories.FirstOrDefault()?.Id;
        ImagePath = "";
        StockText = "0";
        UnitsText = "";
        IsAvailable = true;
    }

    private async Task SaveAsync()
    {
        if (string.IsNullOrWhiteSpace(Name)) { Dialogs.Info("Введите название товара"); return; }
        if (!ParseHelper.TryDecimal(PriceText, out var price) || price <= 0) { Dialogs.Info("Цена должна быть числом больше нуля"); return; }
        if (!ParseHelper.TryInt(StockText, out var stock) || stock < 0) { Dialogs.Info("Остаток должен быть целым числом не меньше нуля"); return; }
        if (CategoryId == null) { Dialogs.Info("Выберите категорию"); return; }

        int? units = null;
        if (!string.IsNullOrWhiteSpace(UnitsText))
        {
            if (!ParseHelper.TryInt(UnitsText, out var u) || u < 1) { Dialogs.Info("Штук в упаковке: целое число от 1 (или оставьте пустым)"); return; }
            units = u;
        }

        var body = new
        {
            name = Name.Trim(),
            price,
            description = Description,
            categoryId = CategoryId.Value,
            imagePath = string.IsNullOrWhiteSpace(ImagePath) ? null : ImagePath.Trim(),
            stock,
            unitsInPack = units,
            isAvailable = IsAvailable
        };

        var saved = Selected == null
            ? await ApiClient.PostAsync<ProductModel>("api/products", body)
            : await ApiClient.PutAsync<ProductModel>($"api/products/{Selected.Id}", body);

        await LoadAsync();
        Selected = Items.FirstOrDefault(p => p.Id == saved.Id);
        Dialogs.Info("Товар сохранён");
    }
}

// ================= Категории =================
public class AdminCategoriesViewModel : ObservableObject
{
    private CategoryModel? _selected;
    private string _name = "";

    public AdminCategoriesViewModel(ObservableCollection<CategoryModel> items)
    {
        Items = items;
        NewCommand = new RelayCommand(_ => Selected = null);
        SaveCommand = new AsyncCommand(SaveAsync);
        DeleteCommand = new AsyncCommand(DeleteAsync, _ => Selected != null);
    }

    public ObservableCollection<CategoryModel> Items { get; }

    public CategoryModel? Selected
    {
        get => _selected;
        set { if (Set(ref _selected, value)) Name = value?.Name ?? ""; }
    }

    public string Name { get => _name; set => Set(ref _name, value); }

    public ICommand NewCommand { get; }
    public ICommand SaveCommand { get; }
    public ICommand DeleteCommand { get; }

    public async Task LoadAsync()
    {
        var selectedId = Selected?.Id;
        var list = await ApiClient.GetAsync<List<CategoryModel>>("api/categories");
        Items.Clear();
        foreach (var c in list) Items.Add(c);
        Selected = selectedId == null ? null : Items.FirstOrDefault(c => c.Id == selectedId);
    }

    private async Task SaveAsync()
    {
        if (string.IsNullOrWhiteSpace(Name)) { Dialogs.Info("Введите название категории"); return; }

        var body = new { name = Name.Trim() };
        var saved = Selected == null
            ? await ApiClient.PostAsync<CategoryModel>("api/categories", body)
            : await ApiClient.PutAsync<CategoryModel>($"api/categories/{Selected.Id}", body);

        await LoadAsync();
        Selected = Items.FirstOrDefault(c => c.Id == saved.Id);
    }

    private async Task DeleteAsync()
    {
        if (Selected == null || !Dialogs.Confirm($"Удалить категорию «{Selected.Name}»?")) return;
        await ApiClient.DeleteAsync($"api/categories/{Selected.Id}");
        Selected = null;
        await LoadAsync();
    }
}

// ================= ПВЗ =================
public class AdminPickupPointsViewModel : ObservableObject
{
    private PickupPointModel? _selected;
    private string _name = "";
    private string _address = "";
    private bool _isActive = true;

    public AdminPickupPointsViewModel()
    {
        NewCommand = new RelayCommand(_ => Selected = null);
        SaveCommand = new AsyncCommand(SaveAsync);
        DeleteCommand = new AsyncCommand(DeleteAsync, _ => Selected != null);
    }

    public ObservableCollection<PickupPointModel> Items { get; } = new();

    public PickupPointModel? Selected
    {
        get => _selected;
        set
        {
            if (!Set(ref _selected, value)) return;
            Name = value?.Name ?? "";
            Address = value?.Address ?? "";
            IsActive = value?.IsActive ?? true;
        }
    }

    public string Name { get => _name; set => Set(ref _name, value); }
    public string Address { get => _address; set => Set(ref _address, value); }
    public bool IsActive { get => _isActive; set => Set(ref _isActive, value); }

    public ICommand NewCommand { get; }
    public ICommand SaveCommand { get; }
    public ICommand DeleteCommand { get; }

    public async Task LoadAsync()
    {
        var selectedId = Selected?.Id;
        var list = await ApiClient.GetAsync<List<PickupPointModel>>("api/pickup-points/all");
        Items.Clear();
        foreach (var p in list) Items.Add(p);
        Selected = selectedId == null ? null : Items.FirstOrDefault(p => p.Id == selectedId);
    }

    private async Task SaveAsync()
    {
        if (string.IsNullOrWhiteSpace(Name) || string.IsNullOrWhiteSpace(Address))
        {
            Dialogs.Info("Заполните название и адрес ПВЗ");
            return;
        }

        var body = new { name = Name.Trim(), address = Address.Trim(), isActive = IsActive };
        var saved = Selected == null
            ? await ApiClient.PostAsync<PickupPointModel>("api/pickup-points", body)
            : await ApiClient.PutAsync<PickupPointModel>($"api/pickup-points/{Selected.Id}", body);

        await LoadAsync();
        Selected = Items.FirstOrDefault(p => p.Id == saved.Id);
    }

    private async Task DeleteAsync()
    {
        if (Selected == null || !Dialogs.Confirm($"Удалить ПВЗ «{Selected.Name}»?")) return;
        await ApiClient.DeleteAsync($"api/pickup-points/{Selected.Id}");
        Selected = null;
        await LoadAsync();
    }
}

// ================= Заказы =================
public class AdminOrdersViewModel : ObservableObject
{
    private OrderModel? _selected;
    private int? _selectedStatusId;

    public AdminOrdersViewModel()
    {
        SaveStatusCommand = new AsyncCommand(SaveStatusAsync, _ => Selected != null && SelectedStatusId != null);
        RefreshCommand = new AsyncCommand(LoadAsync);
    }

    public ObservableCollection<OrderModel> Items { get; } = new();
    public ObservableCollection<OrderStatusModel> Statuses { get; } = new();

    public OrderModel? Selected
    {
        get => _selected;
        set
        {
            if (!Set(ref _selected, value)) return;
            SelectedStatusId = value == null ? null : Statuses.FirstOrDefault(s => s.Name == value.Status)?.Id;
        }
    }

    public int? SelectedStatusId { get => _selectedStatusId; set => Set(ref _selectedStatusId, value); }

    public ICommand SaveStatusCommand { get; }
    public ICommand RefreshCommand { get; }

    public async Task LoadAsync()
    {
        var selectedId = Selected?.Id;

        var statuses = await ApiClient.GetAsync<List<OrderStatusModel>>("api/admin/order-statuses");
        Statuses.Clear();
        foreach (var s in statuses) Statuses.Add(s);

        var orders = await ApiClient.GetAsync<List<OrderModel>>("api/admin/orders?sort=newest");
        Items.Clear();
        foreach (var o in orders) Items.Add(o);

        Selected = selectedId == null ? null : Items.FirstOrDefault(o => o.Id == selectedId);
    }

    private async Task SaveStatusAsync()
    {
        if (Selected == null || SelectedStatusId == null) return;
        var id = Selected.Id;
        await ApiClient.PutAsync($"api/admin/orders/{id}/status", new { statusId = SelectedStatusId.Value });
        await LoadAsync();
        Selected = Items.FirstOrDefault(o => o.Id == id);
    }
}
