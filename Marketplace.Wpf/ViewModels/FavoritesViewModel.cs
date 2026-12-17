using System.Collections.ObjectModel;
using System.Windows.Input;
using Marketplace.Wpf.Infrastructure;
using Marketplace.Wpf.Models;

namespace Marketplace.Wpf.ViewModels;

public class FavoritesViewModel : ViewModelBase
{
    public FavoritesViewModel(INavigator nav) : base(nav)
    {
        OpenCommand = new RelayCommand(p => Nav.GoProduct(((ProductModel)p!).Id));
        RemoveCommand = new AsyncCommand(async p =>
        {
            await ApiClient.DeleteAsync($"api/favorites/{((ProductModel)p!).Id}");
            await LoadAsync();
        });
        MoveToCartCommand = new AsyncCommand(async p =>
        {
            await ApiClient.PostAsync($"api/favorites/{((ProductModel)p!).Id}/to-cart");
            await LoadAsync();
        });
    }

    public ObservableCollection<ProductModel> Items { get; } = new();
    public bool IsEmpty => Items.Count == 0;

    public ICommand OpenCommand { get; }
    public ICommand RemoveCommand { get; }
    public ICommand MoveToCartCommand { get; }

    public override async Task LoadAsync()
    {
        var items = await ApiClient.GetAsync<List<ProductModel>>("api/favorites");
        Items.Clear();
        foreach (var p in items) Items.Add(p);
        OnPropertyChanged(nameof(IsEmpty));
    }
}
