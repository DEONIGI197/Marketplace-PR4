using System.Windows;
using Marketplace.Wpf.ViewModels;

namespace Marketplace.Wpf;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        var vm = new MainViewModel();
        DataContext = vm;
        Loaded += (_, _) => vm.GoCatalog();
    }
}
