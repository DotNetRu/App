using System;
using System.Collections.Generic;
using DotNetRu.Clients.Portable.ViewModel;
using DotNetRu.DataStore.Audit.Models;
using DotNetRu.DataStore.Audit.Services;
using DotNetRu.Mobile.Core.Feed;

namespace DotNetRu.Clients.Portable.Helpers;

public static class Settings
{
    // Essentials and MAUI use the same unscoped preference store on each platform.
    public static Language? CurrentLanguage
    {
        get => FeedPreferences.ReadLanguage(Preferences.Default.Get<string>(nameof(CurrentLanguage), null)) switch
        {
            null => null,
            "ru" => Language.Russian,
            _ => Language.English
        };
        set => Preferences.Default.Set(nameof(CurrentLanguage),
            (value ?? throw new ArgumentNullException(nameof(value))).GetLanguageCode());
    }

    public static IList<SubscriptionModel> CommunitySubscriptions
    {
        get
        {
            var stored = Preferences.Default.Get<string>(nameof(CommunitySubscriptions), null);
            var subscriptions = FeedPreferences.Read(stored, OfflineArchive.Default.Communities, out var migrated);
            if (migrated)
            {
                CommunitySubscriptions = subscriptions;
            }

            return subscriptions;
        }
        set => Preferences.Default.Set(nameof(CommunitySubscriptions), FeedPreferences.Write(value));
    }
}
