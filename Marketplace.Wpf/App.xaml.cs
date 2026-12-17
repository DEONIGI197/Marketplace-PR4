using System.Globalization;
using System.Windows;
using System.Windows.Markup;
using Marketplace.Wpf.Infrastructure;

namespace Marketplace.Wpf;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        // Без этого StringFormat в XAML форматирует числа по en-US (1,234.50 вместо 1 234,50).
        FrameworkElement.LanguageProperty.OverrideMetadata(
            typeof(FrameworkElement),
            new FrameworkPropertyMetadata(XmlLanguage.GetLanguage(CultureInfo.CurrentCulture.IetfLanguageTag)));

        DispatcherUnhandledException += (_, args) =>
        {
            Dialogs.Error(args.Exception);
            args.Handled = true;
        };

        base.OnStartup(e);
    }
}
