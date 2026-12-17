using System.Globalization;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media.Imaging;
using Marketplace.Wpf.Infrastructure;

namespace Marketplace.Wpf.Converters;

public class BoolToVisibilityConverter : IValueConverter
{
    public static readonly BoolToVisibilityConverter Normal = new(false);
    public static readonly BoolToVisibilityConverter Inverse = new(true);

    private readonly bool _invert;
    private BoolToVisibilityConverter(bool invert) => _invert = invert;

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var flag = value is true;
        if (_invert) flag = !flag;
        return flag ? Visibility.Visible : Visibility.Collapsed;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}

/// <summary>Имя файла из БД -> картинка с сервера (wwwroot/images).</summary>
public class ImageUrlConverter : IValueConverter
{
    public static readonly ImageUrlConverter Instance = new();

    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is not string file || string.IsNullOrWhiteSpace(file)) return null;
        try
        {
            return new BitmapImage(new Uri($"{ApiClient.BaseUrl}images/{Uri.EscapeDataString(file)}"));
        }
        catch
        {
            return null;
        }
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
