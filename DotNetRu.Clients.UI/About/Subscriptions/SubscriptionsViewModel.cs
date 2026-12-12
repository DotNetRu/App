using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Input;
using DotNetRu.Clients.UI.Localization;
using DotNetRu.DataStore.Audit.Models;
using DotNetRu.DataStore.Audit.Services;
using DotNetRu.Mobile.Core.Feed;

namespace DotNetRu.Clients.Portable.ViewModel;

public sealed class SubscriptionsViewModel : ViewModelBase
{
    public SubscriptionsViewModel()
    {
        var subscriptions = Helpers.Settings.CommunitySubscriptions;
        if (subscriptions.Count == 0)
        {
            // Let users opt back in without rewriting their stored empty choice.
            subscriptions = FeedPreferences.Defaults(OfflineArchive.Default.Communities);
            foreach (var subscription in subscriptions)
            {
                subscription.IsSelected = false;
            }
        }

        SubscriptionItems = CreateItems(subscriptions);
        SaveSubscriptionsCommand = new Command(async () => await SaveSubscriptionsAsync());
        ResetSubscriptionsCommand = new Command(async () => await ResetSubscriptionsAsync());
    }

    public IReadOnlyList<SubscriptionItemViewModel> SubscriptionItems { get; private set; }
    public ICommand SaveSubscriptionsCommand { get; }
    public ICommand ResetSubscriptionsCommand { get; }

    private IReadOnlyList<SubscriptionItemViewModel> CreateItems(IEnumerable<SubscriptionModel> subscriptions) =>
        subscriptions.Select(item => new SubscriptionItemViewModel(item,
            Resources[item.Community.Name] ?? item.Community.City ?? item.Community.Name,
            new Command(async () => await ExecuteLaunchBrowserAsync(item.Community.VkUrl ??
                new Uri($"https://vk.com/{Uri.EscapeDataString(item.Community.Name)}"))))).ToArray();

    private async Task SaveSubscriptionsAsync()
    {
        Helpers.Settings.CommunitySubscriptions = SubscriptionItems.Select(item => item.Model).ToList();
        await Shell.Current.DisplayAlertAsync(AppResources.Subscriptions, AppResources.SubscriptionsSavedMessage, "OK");
    }

    private async Task ResetSubscriptionsAsync()
    {
        var defaults = FeedPreferences.Defaults(OfflineArchive.Default.Communities);
        Helpers.Settings.CommunitySubscriptions = defaults;
        SubscriptionItems = CreateItems(defaults);
        OnPropertyChanged(nameof(SubscriptionItems));
        await Shell.Current.DisplayAlertAsync(AppResources.Subscriptions, AppResources.SubscriptionsResetedMessage, "OK");
    }
}
