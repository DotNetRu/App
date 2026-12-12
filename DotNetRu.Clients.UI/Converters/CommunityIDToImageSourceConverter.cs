using System;
using System.Globalization;
using DotNetRu.DataStore.Audit.Services;

namespace DotNetRu.Clients.UI.Converters;

public sealed class CommunityIDToImageSourceConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) =>
        ImageSource.FromResource(OfflineArchive.LogoResource(value as string), typeof(OfflineArchive).Assembly);

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
