using System.Globalization;
using System.Windows.Data;

namespace TypeWithVoice.App.Views;

/// <summary>Separates "Ctrl + Alt + Espaço" into its keys, to draw each one.</summary>
public sealed class KeyNames : IValueConverter
{
    public static readonly KeyNames Split = new();

    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) => ((string)value).Split(" + ");

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => throw new NotSupportedException();
}
