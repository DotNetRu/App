using System;
using System.Collections.Generic;
using DotNetRu.Clients.Portable.ViewModel;
using DotNetRu.DataStore.Audit.Models;
using DotNetRu.DataStore.Audit.Services;
using DotNetRu.Mobile.Core.Feed;

namespace DotNetRu.Clients.Portable.Helpers;

public sealed class Settings(IPreferences preferences)
{
    public static Settings Default { get; } = new(Preferences.Default);

    // Essentials and MAUI use the same unscoped preference store on each platform.
    public Language? CurrentLanguage
    {
        get => FeedPreferences.ReadLanguage(preferences.Get<string>(nameof(CurrentLanguage), null)) switch
        {
            null => null,
            "ru" => Language.Russian,
            _ => Language.English
        };
        set => preferences.Set(nameof(CurrentLanguage),
            (value ?? throw new ArgumentNullException(nameof(value))).GetLanguageCode());
    }

    public IList<SubscriptionModel> CommunitySubscriptions
    {
        get
        {
            var stored = preferences.Get<string>(nameof(CommunitySubscriptions), null);
            var subscriptions = FeedPreferences.Read(stored, OfflineArchive.Default.Communities, out var migrated);
            if (migrated)
            {
                CommunitySubscriptions = subscriptions;
            }

            return subscriptions;
        }
        set => preferences.Set(nameof(CommunitySubscriptions), FeedPreferences.Write(value));
    }
}
