using System;
using System.Globalization;
using System.Linq;
using DotNetRu.DataStore.Audit.Models;
using DotNetRu.DataStore.Audit.Services;

namespace DotNetRu.Clients.UI.Converters;

public sealed class TalkLogoConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is not TalkModel talk)
        {
            return null;
        }

        return talk.Speakers.Skip(1).Any()
            ? ImageSource.FromResource(OfflineArchive.LogoResource(talk.CommunityID), typeof(OfflineArchive).Assembly)
            : talk.SpeakerAvatar == null ? null : ImageSource.FromUri(talk.SpeakerAvatar);
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
