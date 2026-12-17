using System.Globalization;

namespace Marketplace.Wpf.Infrastructure;

public static class ParseHelper
{
    /// <summary>Принимает и "99.5", и "99,5".</summary>
    public static bool TryDecimal(string? text, out decimal value) =>
        decimal.TryParse((text ?? "").Trim().Replace(',', '.'),
            NumberStyles.Number, CultureInfo.InvariantCulture, out value);

    public static bool TryInt(string? text, out int value) =>
        int.TryParse((text ?? "").Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out value);
}
